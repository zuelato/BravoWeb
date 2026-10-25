using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using BravoWeb.Data;
using BravoWeb.Models;
using BravoWeb.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/Admin");
});
builder.Services.AddSingleton<TemplateRenderer>();
builder.Services.AddScoped<UserAuthenticationService>();

// Configure cookie authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
    {
        options.LoginPath = "/Auth/Login";
        options.LogoutPath = "/Auth/Logout";
        options.AccessDeniedPath = "/Auth/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization();

// db provider -> "PostgreSQL" or "SQLite" from appsettings
var dbProvider = builder.Configuration.GetValue<string>("DatabaseProvider") ?? "PostgreSQL";
var useSqlite = dbProvider.Equals("SQLite", StringComparison.OrdinalIgnoreCase);

if (useSqlite)
{
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseSqlite(builder.Configuration.GetConnectionString("SqliteConnection")));
}
else
{
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"),
            npgsqlOptions => npgsqlOptions.EnableRetryOnFailure(
                maxRetryCount: 3,
                maxRetryDelay: TimeSpan.FromSeconds(5),
                errorCodesToAdd: null)));
}

var app = builder.Build();

// db init
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    try
    {
        if (useSqlite)
        {
            // sqlite -> drop & recreate (local cache, data comes from pg via pull)
            db.Database.EnsureDeleted();
            db.Database.EnsureCreated();
        }
        else
        {
            // pg -> apply migrations
            db.Database.Migrate();
        }

        if (!db.Users.Any())
        {
            var auth = scope.ServiceProvider.GetRequiredService<UserAuthenticationService>();
            auth.CreateUserAsync("admin", "admin@bravoweb.com", "Admin@12345", "Admin")
                .GetAwaiter()
                .GetResult();
        }

        // upsert template from wwwroot/templates/ files
        CustomTemplate SeedOrUpdateTemplate(
            string name, string icon, string description,
            string htmlFile, string? cssFile, string? jsFile)
        {
            var htmlContent = System.IO.File.ReadAllText(Path.Combine(app.Environment.WebRootPath, "templates", htmlFile));
            var cssContent = cssFile != null ? System.IO.File.ReadAllText(Path.Combine(app.Environment.WebRootPath, "templates", cssFile)) : null;
            var jsContent = jsFile != null ? System.IO.File.ReadAllText(Path.Combine(app.Environment.WebRootPath, "templates", jsFile)) : null;

            var template = db.CustomTemplates.FirstOrDefault(t => t.Name == name);
            if (template == null)
            {
                template = new CustomTemplate
                {
                    Name = name,
                    Icon = icon,
                    Description = description,
                    HtmlContent = htmlContent,
                    CssContent = cssContent,
                    JsContent = jsContent
                };
                db.CustomTemplates.Add(template);
            }
            else
            {
                template.Icon = icon;
                template.Description = description;
                template.HtmlContent = htmlContent;
                template.CssContent = cssContent;
                template.JsContent = jsContent;
            }
            db.SaveChanges();
            return template;
        }

        var catalog = new (string Name, string Icon, string Description, string Html)[]
        {
            ("Mở đầu", "🏠", "Banner đầu trang với ảnh nền, tiêu đề và nút liên hệ.", "hero.html"),
            ("Giới thiệu", "👋", "Ảnh và đoạn giới thiệu kèm 3 ý chính.", "about.html"),
            ("Con số", "📊", "Bốn chỉ số nổi bật của doanh nghiệp.", "stats.html"),
            ("Dịch vụ", "🧩", "Ba thẻ dịch vụ, mỗi thẻ có ảnh, tiêu đề và mô tả.", "services.html"),
            ("Lý do chọn", "✦", "Bốn lý do khách hàng chọn bạn.", "reasons.html"),
            ("Quy trình", "🔁", "Bốn bước hợp tác từ trao đổi đến bàn giao.", "process.html"),
            ("Đội ngũ", "👥", "Bốn thành viên với ảnh, tên và vai trò.", "team.html"),
            ("Khách hàng nói", "💬", "Ba nhận xét kèm ảnh và chức danh.", "quotes.html"),
            ("Logo đối tác", "🤝", "Sáu logo đối tác hoặc khách hàng.", "logos.html"),
            ("Bảng giá", "💳", "Ba gói dịch vụ, gói giữa được nhấn mạnh.", "pricing.html"),
            ("Dự án", "📁", "Ba dự án hoặc case study.", "projects.html"),
            ("Câu hỏi", "❓", "Bốn câu hỏi thường gặp.", "faq.html"),
            ("Kêu gọi", "📣", "Dải kêu gọi hành động cuối trang.", "cta.html"),
            ("Liên hệ", "📍", "Địa chỉ, điện thoại, email và ảnh văn phòng.", "contact.html"),
            ("Thư viện ảnh", "🖼️", "Lưới sáu hình ảnh hoạt động.", "gallery.html"),
            ("Tin tức", "📰", "Ba bài viết với ảnh, chuyên mục và liên kết.", "news.html"),
            ("Giá trị", "◎", "Ba giá trị cốt lõi của công ty.", "values.html"),
            ("Tính năng", "✨", "Ảnh bên cạnh danh sách lợi ích và nút.", "feature.html")
        };

        var catalogNames = catalog.Select(item => item.Name).ToHashSet();
        var obsolete = db.CustomTemplates.Where(t => !catalogNames.Contains(t.Name)).ToList();
        if (obsolete.Count > 0)
        {
            var obsoleteIds = obsolete.Select(t => t.Id).ToList();
            var staleFragments = db.ContentFragments
                .Where(f => f.TemplateId != null && obsoleteIds.Contains(f.TemplateId.Value))
                .ToList();
            db.ContentFragments.RemoveRange(staleFragments);
            db.CustomTemplates.RemoveRange(obsolete);
            db.SaveChanges();
        }

        foreach (var item in catalog)
            SeedOrUpdateTemplate(item.Name, item.Icon, item.Description, item.Html, null, null);

        if (!db.ContentFragments.Any(f => f.PageId == null))
        {
            int IdOf(string name) => db.CustomTemplates.Single(t => t.Name == name).Id;
            db.ContentFragments.AddRange(
                new ContentFragment
                {
                    Name = "mo-dau",
                    HtmlContent = "<!-- rendered from template -->",
                    DisplayOrder = 0,
                    TemplateId = IdOf("Mở đầu"),
                    DataJson = """{"KICKER":"DOANH NGHIỆP","TITLE":"Đồng hành cùng sự phát triển của bạn","SUBTITLE":"Chúng tôi giúp doanh nghiệp vận hành rõ ràng hơn, từ khách hàng đến đội ngũ.","CTA_TEXT":"Liên hệ ngay","CTA_HREF":"#lien-he","BG_IMAGE":""}"""
                },
                new ContentFragment
                {
                    Name = "gioi-thieu",
                    HtmlContent = "<!-- rendered from template -->",
                    DisplayOrder = 1,
                    TemplateId = IdOf("Giới thiệu"),
                    DataJson = """{"KICKER":"VỀ CHÚNG TÔI","TITLE":"Làm việc trực tiếp, nói bằng kết quả","DESC":"Đội ngũ tư vấn và triển khai gắn với từng doanh nghiệp, không dùng một kịch bản cho mọi khách hàng.","ITEM_1":"Trao đổi nhu cầu trước khi đề xuất","ITEM_2":"Triển khai theo từng giai đoạn","ITEM_3":"Đồng hành sau khi bàn giao","IMAGE":""}"""
                },
                new ContentFragment
                {
                    Name = "dich-vu",
                    HtmlContent = "<!-- rendered from template -->",
                    DisplayOrder = 2,
                    TemplateId = IdOf("Dịch vụ"),
                    DataJson = """{"KICKER":"DỊCH VỤ","TITLE":"Việc chúng tôi làm mỗi ngày","SUBTITLE":"Ba nhóm việc doanh nghiệp thường cần khi bắt đầu.","CARD_1_IMAGE":"","CARD_1_TITLE":"Tư vấn vận hành","CARD_1_DESC":"Nhìn lại quy trình hiện tại và chỉ ra chỗ đang chậm.","CARD_2_IMAGE":"","CARD_2_TITLE":"Triển khai","CARD_2_DESC":"Đưa quy trình mới vào việc hằng ngày của đội ngũ.","CARD_3_IMAGE":"","CARD_3_TITLE":"Đào tạo","CARD_3_DESC":"Để người dùng tự chạy được sau khi bàn giao."}"""
                },
                new ContentFragment
                {
                    Name = "con-so",
                    HtmlContent = "<!-- rendered from template -->",
                    DisplayOrder = 3,
                    TemplateId = IdOf("Con số"),
                    DataJson = """{"KICKER":"KẾT QUẢ","TITLE":"Những con số khách hàng hay hỏi","STAT_1_VALUE":"120+","STAT_1_LABEL":"Doanh nghiệp","STAT_2_VALUE":"15","STAT_2_LABEL":"Năm kinh nghiệm","STAT_3_VALUE":"40","STAT_3_LABEL":"Chuyên viên","STAT_4_VALUE":"98%","STAT_4_LABEL":"Hài lòng"}"""
                },
                new ContentFragment
                {
                    Name = "keu-goi",
                    HtmlContent = "<!-- rendered from template -->",
                    DisplayOrder = 4,
                    TemplateId = IdOf("Kêu gọi"),
                    DataJson = """{"KICKER":"BẮT ĐẦU","TITLE":"Trao đổi 30 phút, không ràng buộc","SUBTITLE":"Nói về việc doanh nghiệp đang vướng. Chúng tôi sẽ nói thẳng là có làm được hay không.","CTA_TEXT":"Đặt lịch","CTA_HREF":"#lien-he"}"""
                });
        }

        db.SaveChanges();
    }
    catch (Exception ex)
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while migrating or seeding the database.");
    }
}


// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();  // ← Added authentication middleware
app.UseAuthorization();
app.MapStaticAssets();
app.MapRazorPages();

// mvc routes -> higher priority
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "admin-entry",
    pattern: "admin",
    defaults: new { controller = "AdminEntry", action = "Index" });

// dynamic page catch-all -> lower priority
app.MapControllerRoute(
    name: "dynamic-page",
    pattern: "{slug}",
    defaults: new { controller = "DynamicPage", action = "Show" });

app.Run();
