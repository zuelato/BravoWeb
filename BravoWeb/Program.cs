using System;
using System.Linq;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using BravoWeb.Data;
using BravoWeb.Models;
using BravoWeb.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/Admin");
});
builder.Services.AddSingleton<TemplateRenderer>();
builder.Services.AddScoped<UserAuthenticationService>();
builder.Services.AddScoped<ContentRevisionWriter>();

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

// db provider -> "PostgreSQL" or "SQLite" from appsettings.
// appsettings.json is gitignored, so a fresh clone has no ConnectionStrings.
// Development falls back to local Postgres (user postgres / password postgres) without
// replacing a connection string that is already set.
var useSqlite = DatabaseConfiguration.IsSqlite(builder.Configuration);
var isDevelopment = builder.Environment.IsDevelopment();
string connectionString;
bool usedFallback;
if (useSqlite)
{
    connectionString = DatabaseConfiguration.Resolve(
        builder.Configuration, "SqliteConnection", DatabaseConfiguration.SqliteFallback, isDevelopment, out usedFallback);
}
else
{
    connectionString = DatabaseConfiguration.Resolve(
        builder.Configuration, "DefaultConnection", DatabaseConfiguration.PostgresFallback, isDevelopment, out usedFallback);
}

if (useSqlite)
{
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseSqlite(connectionString));
}
else
{
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseNpgsql(connectionString,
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
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    if (usedFallback)
    {
        logger.LogWarning(
            useSqlite
                ? "Connection string 'SqliteConnection' is empty. Development is using the local SQLite file BravoWeb.db. Copy BravoWeb/appsettings.Example.json to BravoWeb/appsettings.json to set it explicitly."
                : "Connection string 'DefaultConnection' is empty (database '' on server ''). Development is using Host=localhost;Port=5432;Database=bravoweb_db;Username=postgres;Password=postgres. If PostgreSQL rejects the login, copy BravoWeb/appsettings.Example.json to BravoWeb/appsettings.json and set Password to the password chosen when PostgreSQL was installed.");
    }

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

        int TemplateId(string name) => db.CustomTemplates.Single(t => t.Name == name).Id;

        if (!db.SitePages.Any(p => p.Slug == "gioi-thieu"))
        {
            var aboutPage = new SitePage
            {
                Title = "Giới thiệu",
                Slug = "gioi-thieu",
                MetaTitle = "Giới thiệu - Atria",
                MetaDescription = "Đội ngũ, giá trị và cách chúng tôi làm việc cùng doanh nghiệp.",
                IsPublished = true,
                CreatedAt = DateTime.UtcNow
            };
            db.SitePages.Add(aboutPage);
            db.SaveChanges();
            db.ContentFragments.AddRange(
                new ContentFragment
                {
                    Name = "gt-mo-dau",
                    PageId = aboutPage.Id,
                    HtmlContent = "<!-- rendered from template -->",
                    DisplayOrder = 0,
                    TemplateId = TemplateId("Mở đầu"),
                    DataJson = """{"KICKER":"VỀ CHÚNG TÔI","TITLE":"Công ty làm website giới thiệu doanh nghiệp","SUBTITLE":"Atria giúp bạn dựng trang thông tin rõ ràng bằng các khối sẵn, không cần lập trình.","CTA_TEXT":"Xem dịch vụ","CTA_HREF":"/#","BG_IMAGE":""}"""
                },
                new ContentFragment
                {
                    Name = "gt-noi-dung",
                    PageId = aboutPage.Id,
                    HtmlContent = "<!-- rendered from template -->",
                    DisplayOrder = 1,
                    TemplateId = TemplateId("Giới thiệu"),
                    DataJson = """{"KICKER":"CÁCH LÀM","TITLE":"Một quy trình ngắn, dễ theo dõi","DESC":"Từ trao đổi nhu cầu đến bàn giao website, mỗi bước đều có đầu ra cụ thể.","ITEM_1":"Khảo sát nội dung và mục tiêu","ITEM_2":"Chọn template và điền thông tin","ITEM_3":"Xuất bản và chỉnh sửa khi cần","IMAGE":""}"""
                },
                new ContentFragment
                {
                    Name = "gt-gia-tri",
                    PageId = aboutPage.Id,
                    HtmlContent = "<!-- rendered from template -->",
                    DisplayOrder = 2,
                    TemplateId = TemplateId("Giá trị"),
                    DataJson = """{"KICKER":"GIÁ TRỊ","TITLE":"Ba điều chúng tôi giữ khi làm việc","SUBTITLE":"Đủ để hội đồng và khách hiểu hướng đi của sản phẩm.","VALUE_1_TITLE":"Rõ việc","VALUE_1_DESC":"Mỗi block chỉ làm một việc trên trang.","VALUE_2_TITLE":"Dễ chỉnh","VALUE_2_DESC":"Sửa chữ và ảnh ngay trên bản xem trước.","VALUE_3_TITLE":"Ổn định","VALUE_3_DESC":"Dữ liệu lưu PostgreSQL, chạy được ngoài Visual Studio."}"""
                },
                new ContentFragment
                {
                    Name = "gt-keu-goi",
                    PageId = aboutPage.Id,
                    HtmlContent = "<!-- rendered from template -->",
                    DisplayOrder = 3,
                    TemplateId = TemplateId("Kêu gọi"),
                    DataJson = """{"KICKER":"TIẾP THEO","TITLE":"Muốn xem trang liên hệ?","SUBTITLE":"Địa chỉ, điện thoại và câu hỏi thường gặp nằm ở slug riêng.","CTA_TEXT":"Sang trang liên hệ","CTA_HREF":"/lien-he"}"""
                });
        }

        if (!db.SitePages.Any(p => p.Slug == "lien-he"))
        {
            var contactPage = new SitePage
            {
                Title = "Liên hệ",
                Slug = "lien-he",
                MetaTitle = "Liên hệ - Atria",
                MetaDescription = "Địa chỉ, điện thoại, email và câu hỏi thường gặp khi bắt đầu dựng website.",
                IsPublished = true,
                CreatedAt = DateTime.UtcNow
            };
            db.SitePages.Add(contactPage);
            db.SaveChanges();
            db.ContentFragments.AddRange(
                new ContentFragment
                {
                    Name = "lh-lien-he",
                    PageId = contactPage.Id,
                    HtmlContent = "<!-- rendered from template -->",
                    DisplayOrder = 0,
                    TemplateId = TemplateId("Liên hệ"),
                    DataJson = """{"KICKER":"LIÊN HỆ","TITLE":"Nói chuyện trực tiếp với chúng tôi","SUBTITLE":"Dùng trang này trong demo để hội đồng thấy slug và block hoạt động ngoài trang chủ.","ADDRESS":"Quận 1, TP. Hồ Chí Minh","PHONE":"0900 000 000","EMAIL":"hello@atria.local","HOURS":"Thứ 2 – Thứ 6, 8:00–17:30","IMAGE":""}"""
                },
                new ContentFragment
                {
                    Name = "lh-cau-hoi",
                    PageId = contactPage.Id,
                    HtmlContent = "<!-- rendered from template -->",
                    DisplayOrder = 1,
                    TemplateId = TemplateId("Câu hỏi"),
                    DataJson = """{"KICKER":"FAQ","TITLE":"Câu hỏi khi bắt đầu","FAQ_1_Q":"Cần biết lập trình không?","FAQ_1_A":"Không. Chọn template, điền chữ và ảnh, rồi xuất bản.","FAQ_2_Q":"Sửa nội dung sau khi lên web được không?","FAQ_2_A":"Được. Vào /admin, mở block và chỉnh trên bản xem trước.","FAQ_3_Q":"Ảnh tải lên giới hạn thế nào?","FAQ_3_A":"JPG, PNG, WEBP, GIF, tối đa 5MB mỗi ảnh.","FAQ_4_Q":"Có tách trang công khai và quản trị không?","FAQ_4_A":"Có. Khách xem site bình thường; quản trị chỉ qua slug /admin."}"""
                },
                new ContentFragment
                {
                    Name = "lh-keu-goi",
                    PageId = contactPage.Id,
                    HtmlContent = "<!-- rendered from template -->",
                    DisplayOrder = 2,
                    TemplateId = TemplateId("Kêu gọi"),
                    DataJson = """{"KICKER":"BẮT ĐẦU","TITLE":"Sẵn sàng dựng trang của bạn","SUBTITLE":"Đăng nhập quản trị, thêm block, xuất bản slug mới.","CTA_TEXT":"Về trang chủ","CTA_HREF":"/"}"""
                });
        }

        db.SaveChanges();
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "An error occurred while migrating or seeding the database.");
    }
}


// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseForwardedHeaders();
if (app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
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
