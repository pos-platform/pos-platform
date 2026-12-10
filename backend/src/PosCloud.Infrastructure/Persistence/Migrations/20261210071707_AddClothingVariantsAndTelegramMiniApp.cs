using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PosCloud.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClothingVariantsAndTelegramMiniApp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "TelegramUserId",
                table: "ShopUsers",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Color",
                table: "Products",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Material",
                table: "Products",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ModelName",
                table: "Products",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Size",
                table: "Products",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "VariantGroupId",
                table: "Products",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StoreCategory",
                table: "Organizations",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "CoverImageUrls",
                table: "OnlineStoreSettings",
                type: "character varying(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TelegramBotToken",
                table: "OnlineStoreSettings",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TelegramBotUsername",
                table: "OnlineStoreSettings",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "TelegramMiniAppEnabled",
                table: "OnlineStoreSettings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "TelegramNotifyChatIds",
                table: "OnlineStoreSettings",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Channel",
                table: "OnlineOrders",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_ShopUsers_TelegramUserId",
                table: "ShopUsers",
                column: "TelegramUserId",
                unique: true,
                filter: "\"TelegramUserId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Products_VariantGroupId",
                table: "Products",
                column: "VariantGroupId",
                filter: "\"VariantGroupId\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ShopUsers_TelegramUserId",
                table: "ShopUsers");

            migrationBuilder.DropIndex(
                name: "IX_Products_VariantGroupId",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "TelegramUserId",
                table: "ShopUsers");

            migrationBuilder.DropColumn(
                name: "Color",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "Material",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "ModelName",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "Size",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "VariantGroupId",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "StoreCategory",
                table: "Organizations");

            migrationBuilder.DropColumn(
                name: "CoverImageUrls",
                table: "OnlineStoreSettings");

            migrationBuilder.DropColumn(
                name: "TelegramBotToken",
                table: "OnlineStoreSettings");

            migrationBuilder.DropColumn(
                name: "TelegramBotUsername",
                table: "OnlineStoreSettings");

            migrationBuilder.DropColumn(
                name: "TelegramMiniAppEnabled",
                table: "OnlineStoreSettings");

            migrationBuilder.DropColumn(
                name: "TelegramNotifyChatIds",
                table: "OnlineStoreSettings");

            migrationBuilder.DropColumn(
                name: "Channel",
                table: "OnlineOrders");
        }
    }
}
