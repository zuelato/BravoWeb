using BravoWeb.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BravoWeb.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261125093900_AddCustomTemplateIsBuiltIn")]
    public class AddCustomTemplateIsBuiltIn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsBuiltIn",
                table: "CustomTemplates",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("""
                UPDATE "CustomTemplates"
                SET "IsBuiltIn" = TRUE
                WHERE "Name" IN (
                    'Mở đầu',
                    'Giới thiệu',
                    'Con số',
                    'Dịch vụ',
                    'Lý do chọn',
                    'Quy trình',
                    'Đội ngũ',
                    'Khách hàng nói',
                    'Logo đối tác',
                    'Bảng giá',
                    'Dự án',
                    'Câu hỏi',
                    'Kêu gọi',
                    'Liên hệ',
                    'Thư viện ảnh',
                    'Tin tức',
                    'Giá trị',
                    'Tính năng'
                );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsBuiltIn",
                table: "CustomTemplates");
        }
    }
}
