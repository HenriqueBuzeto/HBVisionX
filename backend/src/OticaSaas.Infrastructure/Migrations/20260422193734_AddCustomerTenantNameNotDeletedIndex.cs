using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerTenantNameNotDeletedIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "CREATE INDEX IF NOT EXISTS idx_customers_tenant_name_not_deleted ON customers (tenant_id, name) WHERE deleted_at IS NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS idx_customers_tenant_name_not_deleted;");
        }
    }
}
#if false
                name: "CreatedAt",
                table: "tenants",
                newName: "created_at");

            migrationBuilder.RenameColumn(
                name: "Tags",
                table: "suppliers",
                newName: "tags");

            migrationBuilder.RenameColumn(
                name: "Notes",
                table: "suppliers",
                newName: "notes");

            migrationBuilder.RenameColumn(
                name: "Name",
                table: "suppliers",
                newName: "name");

            migrationBuilder.RenameColumn(
                name: "Document",
                table: "suppliers",
                newName: "document");

            migrationBuilder.RenameColumn(
                name: "Contact",
                table: "suppliers",
                newName: "contact");

            migrationBuilder.RenameColumn(
                name: "Address",
                table: "suppliers",
                newName: "address");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "suppliers",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "suppliers",
                newName: "updated_by");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "suppliers",
                newName: "updated_at");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "suppliers",
                newName: "tenant_id");

            migrationBuilder.RenameColumn(
                name: "DeletedAt",
                table: "suppliers",
                newName: "deleted_at");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "suppliers",
                newName: "created_by");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "suppliers",
                newName: "created_at");

            migrationBuilder.RenameColumn(
                name: "Type",
                table: "sales",
                newName: "type");

            migrationBuilder.RenameColumn(
                name: "Status",
                table: "sales",
                newName: "status");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "sales",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "sales",
                newName: "updated_by");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "sales",
                newName: "updated_at");

            migrationBuilder.RenameColumn(
                name: "TotalAmount",
                table: "sales",
                newName: "total_amount");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "sales",
                newName: "tenant_id");

            migrationBuilder.RenameColumn(
                name: "SellerUserId",
                table: "sales",
                newName: "seller_user_id");

            migrationBuilder.RenameColumn(
                name: "DoctorId",
                table: "sales",
                newName: "doctor_id");

            migrationBuilder.RenameColumn(
                name: "DeletedAt",
                table: "sales",
                newName: "deleted_at");

            migrationBuilder.RenameColumn(
                name: "CustomerId",
                table: "sales",
                newName: "customer_id");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "sales",
                newName: "created_by");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "sales",
                newName: "created_at");

            migrationBuilder.RenameColumn(
                name: "BranchId",
                table: "sales",
                newName: "branch_id");

            migrationBuilder.RenameIndex(
                name: "ix_sales_tenant_created_at_desc",
                table: "sales",
                newName: "ix_sales_tenant_id_created_at_desc");

            migrationBuilder.RenameIndex(
                name: "ix_sales_tenant_branch_created_at",
                table: "sales",
                newName: "ix_sales_tenant_id_branch_id_created_at_desc");

            migrationBuilder.RenameIndex(
                name: "IX_sales_SellerUserId",
                table: "sales",
                newName: "IX_sales_seller_user_id");

            migrationBuilder.RenameIndex(
                name: "IX_sales_DoctorId",
                table: "sales",
                newName: "IX_sales_doctor_id");

            migrationBuilder.RenameIndex(
                name: "IX_sales_CustomerId",
                table: "sales",
                newName: "IX_sales_customer_id");

            migrationBuilder.RenameIndex(
                name: "IX_sales_BranchId",
                table: "sales",
                newName: "IX_sales_branch_id");

            migrationBuilder.RenameColumn(
                name: "Quantity",
                table: "sale_items",
                newName: "quantity");

            migrationBuilder.RenameColumn(
                name: "Description",
                table: "sale_items",
                newName: "description");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "sale_items",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "sale_items",
                newName: "updated_by");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "sale_items",
                newName: "updated_at");

            migrationBuilder.RenameColumn(
                name: "UnitPrice",
                table: "sale_items",
                newName: "unit_price");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "sale_items",
                newName: "tenant_id");

            migrationBuilder.RenameColumn(
                name: "SaleId",
                table: "sale_items",
                newName: "sale_id");

            migrationBuilder.RenameColumn(
                name: "ProductId",
                table: "sale_items",
                newName: "product_id");

            migrationBuilder.RenameColumn(
                name: "LineTotal",
                table: "sale_items",
                newName: "line_total");

            migrationBuilder.RenameColumn(
                name: "DeletedAt",
                table: "sale_items",
                newName: "deleted_at");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "sale_items",
                newName: "created_by");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "sale_items",
                newName: "created_at");

            migrationBuilder.RenameColumn(
                name: "BranchId",
                table: "sale_items",
                newName: "branch_id");

            migrationBuilder.RenameIndex(
                name: "ix_sale_items_tenant_product",
                table: "sale_items",
                newName: "ix_sale_items_tenant_id_product_id");

            migrationBuilder.RenameIndex(
                name: "ix_sale_items_tenant_branch",
                table: "sale_items",
                newName: "ix_sale_items_tenant_id_branch_id");

            migrationBuilder.RenameIndex(
                name: "IX_sale_items_ProductId",
                table: "sale_items",
                newName: "IX_sale_items_product_id");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "refresh_tokens",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "UserId",
                table: "refresh_tokens",
                newName: "user_id");

            migrationBuilder.RenameColumn(
                name: "TokenHash",
                table: "refresh_tokens",
                newName: "token_hash");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "refresh_tokens",
                newName: "tenant_id");

            migrationBuilder.RenameColumn(
                name: "RevokedAt",
                table: "refresh_tokens",
                newName: "revoked_at");

            migrationBuilder.RenameColumn(
                name: "ExpiresAt",
                table: "refresh_tokens",
                newName: "expires_at");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "refresh_tokens",
                newName: "created_at");

            migrationBuilder.RenameIndex(
                name: "IX_refresh_tokens_UserId",
                table: "refresh_tokens",
                newName: "IX_refresh_tokens_user_id");

            migrationBuilder.RenameColumn(
                name: "Name",
                table: "profiles",
                newName: "name");

            migrationBuilder.RenameColumn(
                name: "Description",
                table: "profiles",
                newName: "description");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "profiles",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "profiles",
                newName: "updated_at");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "profiles",
                newName: "tenant_id");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "profiles",
                newName: "created_at");

            migrationBuilder.RenameColumn(
                name: "PermissionId",
                table: "profile_permissions",
                newName: "permission_id");

            migrationBuilder.RenameColumn(
                name: "ProfileId",
                table: "profile_permissions",
                newName: "profile_id");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "profile_permissions",
                newName: "tenant_id");

            migrationBuilder.RenameIndex(
                name: "IX_profile_permissions_ProfileId",
                table: "profile_permissions",
                newName: "IX_profile_permissions_profile_id");

            migrationBuilder.RenameIndex(
                name: "IX_profile_permissions_PermissionId",
                table: "profile_permissions",
                newName: "IX_profile_permissions_permission_id");

            migrationBuilder.RenameColumn(
                name: "Status",
                table: "products",
                newName: "status");

            migrationBuilder.RenameColumn(
                name: "Sku",
                table: "products",
                newName: "sku");

            migrationBuilder.RenameColumn(
                name: "Price",
                table: "products",
                newName: "price");

            migrationBuilder.RenameColumn(
                name: "Name",
                table: "products",
                newName: "name");

            migrationBuilder.RenameColumn(
                name: "Description",
                table: "products",
                newName: "description");

            migrationBuilder.RenameColumn(
                name: "Cost",
                table: "products",
                newName: "cost");

            migrationBuilder.RenameColumn(
                name: "Attributes",
                table: "products",
                newName: "attributes");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "products",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "products",
                newName: "updated_by");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "products",
                newName: "updated_at");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "products",
                newName: "tenant_id");

            migrationBuilder.RenameColumn(
                name: "TaxProfile",
                table: "products",
                newName: "tax_profile");

            migrationBuilder.RenameColumn(
                name: "StockControl",
                table: "products",
                newName: "stock_control");

            migrationBuilder.RenameColumn(
                name: "DeletedAt",
                table: "products",
                newName: "deleted_at");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "products",
                newName: "created_by");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "products",
                newName: "created_at");

            migrationBuilder.RenameColumn(
                name: "CollectionId",
                table: "products",
                newName: "collection_id");

            migrationBuilder.RenameColumn(
                name: "CategoryId",
                table: "products",
                newName: "category_id");

            migrationBuilder.RenameColumn(
                name: "BrandId",
                table: "products",
                newName: "brand_id");

            migrationBuilder.RenameIndex(
                name: "IX_products_CollectionId",
                table: "products",
                newName: "IX_products_collection_id");

            migrationBuilder.RenameIndex(
                name: "IX_products_CategoryId",
                table: "products",
                newName: "IX_products_category_id");

            migrationBuilder.RenameIndex(
                name: "IX_products_BrandId",
                table: "products",
                newName: "IX_products_brand_id");

            migrationBuilder.RenameColumn(
                name: "Name",
                table: "product_collections",
                newName: "name");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "product_collections",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "product_collections",
                newName: "updated_by");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "product_collections",
                newName: "updated_at");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "product_collections",
                newName: "tenant_id");

            migrationBuilder.RenameColumn(
                name: "DeletedAt",
                table: "product_collections",
                newName: "deleted_at");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "product_collections",
                newName: "created_by");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "product_collections",
                newName: "created_at");

            migrationBuilder.RenameColumn(
                name: "Name",
                table: "product_categories",
                newName: "name");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "product_categories",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "product_categories",
                newName: "updated_by");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "product_categories",
                newName: "updated_at");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "product_categories",
                newName: "tenant_id");

            migrationBuilder.RenameColumn(
                name: "ParentId",
                table: "product_categories",
                newName: "parent_id");

            migrationBuilder.RenameColumn(
                name: "DeletedAt",
                table: "product_categories",
                newName: "deleted_at");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "product_categories",
                newName: "created_by");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "product_categories",
                newName: "created_at");

            migrationBuilder.RenameIndex(
                name: "IX_product_categories_ParentId",
                table: "product_categories",
                newName: "IX_product_categories_parent_id");

            migrationBuilder.RenameColumn(
                name: "Name",
                table: "product_brands",
                newName: "name");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "product_brands",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "product_brands",
                newName: "updated_by");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "product_brands",
                newName: "updated_at");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "product_brands",
                newName: "tenant_id");

            migrationBuilder.RenameColumn(
                name: "DeletedAt",
                table: "product_brands",
                newName: "deleted_at");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "product_brands",
                newName: "created_by");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "product_brands",
                newName: "created_at");

            migrationBuilder.RenameColumn(
                name: "Description",
                table: "permissions",
                newName: "description");

            migrationBuilder.RenameColumn(
                name: "Code",
                table: "permissions",
                newName: "code");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "permissions",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "Tags",
                table: "laboratories",
                newName: "tags");

            migrationBuilder.RenameColumn(
                name: "Notes",
                table: "laboratories",
                newName: "notes");

            migrationBuilder.RenameColumn(
                name: "Name",
                table: "laboratories",
                newName: "name");

            migrationBuilder.RenameColumn(
                name: "Contact",
                table: "laboratories",
                newName: "contact");

            migrationBuilder.RenameColumn(
                name: "Address",
                table: "laboratories",
                newName: "address");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "laboratories",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "laboratories",
                newName: "updated_by");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "laboratories",
                newName: "updated_at");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "laboratories",
                newName: "tenant_id");

            migrationBuilder.RenameColumn(
                name: "DeletedAt",
                table: "laboratories",
                newName: "deleted_at");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "laboratories",
                newName: "created_by");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "laboratories",
                newName: "created_at");

            migrationBuilder.RenameColumn(
                name: "Tags",
                table: "insurances",
                newName: "tags");

            migrationBuilder.RenameColumn(
                name: "Notes",
                table: "insurances",
                newName: "notes");

            migrationBuilder.RenameColumn(
                name: "Name",
                table: "insurances",
                newName: "name");

            migrationBuilder.RenameColumn(
                name: "Contact",
                table: "insurances",
                newName: "contact");

            migrationBuilder.RenameColumn(
                name: "Address",
                table: "insurances",
                newName: "address");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "insurances",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "insurances",
                newName: "updated_by");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "insurances",
                newName: "updated_at");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "insurances",
                newName: "tenant_id");

            migrationBuilder.RenameColumn(
                name: "DeletedAt",
                table: "insurances",
                newName: "deleted_at");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "insurances",
                newName: "created_by");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "insurances",
                newName: "created_at");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "entity_attachments",
                newName: "created_at");

            migrationBuilder.RenameColumn(
                name: "EntityId",
                table: "entity_attachments",
                newName: "entity_id");

            migrationBuilder.RenameColumn(
                name: "EntityType",
                table: "entity_attachments",
                newName: "entity_type");

            migrationBuilder.RenameColumn(
                name: "AttachmentId",
                table: "entity_attachments",
                newName: "attachment_id");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "entity_attachments",
                newName: "tenant_id");

            migrationBuilder.RenameIndex(
                name: "IX_entity_attachments_AttachmentId",
                table: "entity_attachments",
                newName: "IX_entity_attachments_attachment_id");

            migrationBuilder.RenameColumn(
                name: "Tags",
                table: "doctors",
                newName: "tags");

            migrationBuilder.RenameColumn(
                name: "Specialty",
                table: "doctors",
                newName: "specialty");

            migrationBuilder.RenameColumn(
                name: "Phone",
                table: "doctors",
                newName: "phone");

            migrationBuilder.RenameColumn(
                name: "Notes",
                table: "doctors",
                newName: "notes");

            migrationBuilder.RenameColumn(
                name: "Name",
                table: "doctors",
                newName: "name");

            migrationBuilder.RenameColumn(
                name: "Email",
                table: "doctors",
                newName: "email");

            migrationBuilder.RenameColumn(
                name: "Crm",
                table: "doctors",
                newName: "crm");

            migrationBuilder.RenameColumn(
                name: "Cpf",
                table: "doctors",
                newName: "cpf");

            migrationBuilder.RenameColumn(
                name: "Address",
                table: "doctors",
                newName: "address");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "doctors",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "doctors",
                newName: "updated_by");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "doctors",
                newName: "updated_at");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "doctors",
                newName: "tenant_id");

            migrationBuilder.RenameColumn(
                name: "DeletedAt",
                table: "doctors",
                newName: "deleted_at");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "doctors",
                newName: "created_by");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "doctors",
                newName: "created_at");

            migrationBuilder.RenameColumn(
                name: "Whatsapp",
                table: "customers",
                newName: "whatsapp");

            migrationBuilder.RenameColumn(
                name: "Tags",
                table: "customers",
                newName: "tags");

            migrationBuilder.RenameColumn(
                name: "Rg",
                table: "customers",
                newName: "rg");

            migrationBuilder.RenameColumn(
                name: "Phone",
                table: "customers",
                newName: "phone");

            migrationBuilder.RenameColumn(
                name: "Notes",
                table: "customers",
                newName: "notes");

            migrationBuilder.RenameColumn(
                name: "Name",
                table: "customers",
                newName: "name");

            migrationBuilder.RenameColumn(
                name: "Gender",
                table: "customers",
                newName: "gender");

            migrationBuilder.RenameColumn(
                name: "Email",
                table: "customers",
                newName: "email");

            migrationBuilder.RenameColumn(
                name: "Cpf",
                table: "customers",
                newName: "cpf");

            migrationBuilder.RenameColumn(
                name: "Address",
                table: "customers",
                newName: "address");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "customers",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "customers",
                newName: "updated_by");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "customers",
                newName: "updated_at");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "customers",
                newName: "tenant_id");

            migrationBuilder.RenameColumn(
                name: "OriginBranchId",
                table: "customers",
                newName: "origin_branch_id");

            migrationBuilder.RenameColumn(
                name: "InsuranceId",
                table: "customers",
                newName: "insurance_id");

            migrationBuilder.RenameColumn(
                name: "DeletedAt",
                table: "customers",
                newName: "deleted_at");

            migrationBuilder.RenameColumn(
                name: "CustomerType",
                table: "customers",
                newName: "customer_type");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "customers",
                newName: "created_by");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "customers",
                newName: "created_at");

            migrationBuilder.RenameColumn(
                name: "BirthDate",
                table: "customers",
                newName: "birth_date");

            migrationBuilder.RenameIndex(
                name: "IX_customers_InsuranceId",
                table: "customers",
                newName: "IX_customers_insurance_id");

            migrationBuilder.RenameColumn(
                name: "Status",
                table: "customer_change_requests",
                newName: "status");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "customer_change_requests",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "customer_change_requests",
                newName: "tenant_id");

            migrationBuilder.RenameColumn(
                name: "ReviewedBy",
                table: "customer_change_requests",
                newName: "reviewed_by");

            migrationBuilder.RenameColumn(
                name: "ReviewedAt",
                table: "customer_change_requests",
                newName: "reviewed_at");

            migrationBuilder.RenameColumn(
                name: "ReviewNotes",
                table: "customer_change_requests",
                newName: "review_notes");

            migrationBuilder.RenameColumn(
                name: "RequestedChanges",
                table: "customer_change_requests",
                newName: "requested_changes");

            migrationBuilder.RenameColumn(
                name: "RequestedBy",
                table: "customer_change_requests",
                newName: "requested_by");

            migrationBuilder.RenameColumn(
                name: "RequestedAt",
                table: "customer_change_requests",
                newName: "requested_at");

            migrationBuilder.RenameColumn(
                name: "CustomerId",
                table: "customer_change_requests",
                newName: "customer_id");

            migrationBuilder.RenameIndex(
                name: "IX_customer_change_requests_CustomerId",
                table: "customer_change_requests",
                newName: "IX_customer_change_requests_customer_id");

            migrationBuilder.RenameColumn(
                name: "Status",
                table: "cash_sessions",
                newName: "status");

            migrationBuilder.RenameColumn(
                name: "Shift",
                table: "cash_sessions",
                newName: "shift");

            migrationBuilder.RenameColumn(
                name: "Notes",
                table: "cash_sessions",
                newName: "notes");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "cash_sessions",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "cash_sessions",
                newName: "tenant_id");

            migrationBuilder.RenameColumn(
                name: "OperatorUserId",
                table: "cash_sessions",
                newName: "operator_user_id");

            migrationBuilder.RenameColumn(
                name: "OperatorName",
                table: "cash_sessions",
                newName: "operator_name");

            migrationBuilder.RenameColumn(
                name: "OpeningAmount",
                table: "cash_sessions",
                newName: "opening_amount");

            migrationBuilder.RenameColumn(
                name: "OpenedBy",
                table: "cash_sessions",
                newName: "opened_by");

            migrationBuilder.RenameColumn(
                name: "OpenedAt",
                table: "cash_sessions",
                newName: "opened_at");

            migrationBuilder.RenameColumn(
                name: "InitialByMethodCents",
                table: "cash_sessions",
                newName: "initial_by_method_cents");

            migrationBuilder.RenameColumn(
                name: "ClosingAmount",
                table: "cash_sessions",
                newName: "closing_amount");

            migrationBuilder.RenameColumn(
                name: "ClosedBy",
                table: "cash_sessions",
                newName: "closed_by");

            migrationBuilder.RenameColumn(
                name: "ClosedAt",
                table: "cash_sessions",
                newName: "closed_at");

            migrationBuilder.RenameColumn(
                name: "CashLabel",
                table: "cash_sessions",
                newName: "cash_label");

            migrationBuilder.RenameColumn(
                name: "CashId",
                table: "cash_sessions",
                newName: "cash_id");

            migrationBuilder.RenameColumn(
                name: "BranchId",
                table: "cash_sessions",
                newName: "branch_id");

            migrationBuilder.RenameIndex(
                name: "IX_cash_sessions_BranchId",
                table: "cash_sessions",
                newName: "IX_cash_sessions_branch_id");

            migrationBuilder.RenameColumn(
                name: "Type",
                table: "cash_movements",
                newName: "type");

            migrationBuilder.RenameColumn(
                name: "Description",
                table: "cash_movements",
                newName: "description");

            migrationBuilder.RenameColumn(
                name: "Amount",
                table: "cash_movements",
                newName: "amount");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "cash_movements",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "cash_movements",
                newName: "tenant_id");

            migrationBuilder.RenameColumn(
                name: "PaymentMethod",
                table: "cash_movements",
                newName: "payment_method");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "cash_movements",
                newName: "created_by");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "cash_movements",
                newName: "created_at");

            migrationBuilder.RenameColumn(
                name: "CashSessionId",
                table: "cash_movements",
                newName: "cash_session_id");

            migrationBuilder.RenameColumn(
                name: "BranchId",
                table: "cash_movements",
                newName: "branch_id");

            migrationBuilder.RenameIndex(
                name: "IX_cash_movements_CashSessionId",
                table: "cash_movements",
                newName: "IX_cash_movements_cash_session_id");

            migrationBuilder.RenameColumn(
                name: "Name",
                table: "branches",
                newName: "name");

            migrationBuilder.RenameColumn(
                name: "Code",
                table: "branches",
                newName: "code");

            migrationBuilder.RenameColumn(
                name: "Address",
                table: "branches",
                newName: "address");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "branches",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "branches",
                newName: "updated_at");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "branches",
                newName: "tenant_id");

            migrationBuilder.RenameColumn(
                name: "DeletedAt",
                table: "branches",
                newName: "deleted_at");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "branches",
                newName: "created_at");

            migrationBuilder.RenameColumn(
                name: "Metadata",
                table: "audit_events",
                newName: "metadata");

            migrationBuilder.RenameColumn(
                name: "Action",
                table: "audit_events",
                newName: "action");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "audit_events",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "audit_events",
                newName: "tenant_id");

            migrationBuilder.RenameColumn(
                name: "OccurredAt",
                table: "audit_events",
                newName: "occurred_at");

            migrationBuilder.RenameColumn(
                name: "EntityType",
                table: "audit_events",
                newName: "entity_type");

            migrationBuilder.RenameColumn(
                name: "EntityId",
                table: "audit_events",
                newName: "entity_id");

            migrationBuilder.RenameColumn(
                name: "ActorUserId",
                table: "audit_events",
                newName: "actor_user_id");

            migrationBuilder.RenameColumn(
                name: "Checksum",
                table: "attachments",
                newName: "checksum");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "attachments",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "attachments",
                newName: "tenant_id");

            migrationBuilder.RenameColumn(
                name: "StorageProvider",
                table: "attachments",
                newName: "storage_provider");

            migrationBuilder.RenameColumn(
                name: "StorageKey",
                table: "attachments",
                newName: "storage_key");

            migrationBuilder.RenameColumn(
                name: "SizeBytes",
                table: "attachments",
                newName: "size_bytes");

            migrationBuilder.RenameColumn(
                name: "FileName",
                table: "attachments",
                newName: "file_name");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "attachments",
                newName: "created_by");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "attachments",
                newName: "created_at");

            migrationBuilder.RenameColumn(
                name: "ContentType",
                table: "attachments",
                newName: "content_type");

            migrationBuilder.AddColumn<string>(
                name: "avatar_url",
                table: "users",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "cpf",
                table: "users",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "department",
                table: "users",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "display_name",
                table: "users",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "internal_code",
                table: "users",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "invalid_login_attempts",
                table: "users",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "is_backoffice_user",
                table: "users",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_locked",
                table: "users",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "is_pdv_user",
                table: "users",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "job_title",
                table: "users",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_login_at",
                table: "users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "locked_reason",
                table: "users",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "mfa_enabled",
                table: "users",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "password_expires_at",
                table: "users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "phone",
                table: "users",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "pin_hash",
                table: "users",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "primary_branch_id",
                table: "users",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "supervisor_code_hash",
                table: "users",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "username",
                table: "users",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "discount_amount",
                table: "sales",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "notes",
                table: "sales",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "sale_number",
                table: "sales",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "sold_at",
                table: "sales",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "subtotal_amount",
                table: "sales",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "hierarchy_level",
                table: "profiles",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "inherits_profile_id",
                table: "profiles",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_system",
                table: "profiles",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "notes",
                table: "profiles",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "requires_approval_for_sensitive_actions",
                table: "profiles",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "status",
                table: "profiles",
                type: "text",
                nullable: false,
                defaultValue: "active");

            migrationBuilder.AddColumn<string>(
                name: "type",
                table: "profiles",
                type: "text",
                nullable: false,
                defaultValue: "mixed");

            migrationBuilder.AddColumn<string>(
                name: "access_mode",
                table: "profile_permissions",
                type: "text",
                nullable: false,
                defaultValue: "allow");

            migrationBuilder.AddColumn<string>(
                name: "limit_payload",
                table: "profile_permissions",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "limit_value",
                table: "profile_permissions",
                type: "numeric",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "action",
                table: "permissions",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "display_name",
                table: "permissions",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "module",
                table: "permissions",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "resource",
                table: "permissions",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "sort_order",
                table: "permissions",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddPrimaryKey(
                name: "pk_sales",
                table: "sales",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_sale_items",
                table: "sale_items",
                column: "id");

            migrationBuilder.CreateTable(
                name: "cash_registers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false, defaultValue: "active"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cash_registers", x => x.id);
                    table.CheckConstraint("ck_cash_registers_status_valid", "status IN ('active','inactive')");
                    table.ForeignKey(
                        name: "fk_cash_registers_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "permission_change_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    actor_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    target_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    target_profile_id = table.Column<Guid>(type: "uuid", nullable: true),
                    action = table.Column<string>(type: "text", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: true),
                    before = table.Column<string>(type: "jsonb", nullable: true),
                    after = table.Column<string>(type: "jsonb", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_permission_change_logs", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "sale_payments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    sale_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    cash_session_id = table.Column<Guid>(type: "uuid", nullable: true),
                    method = table.Column<string>(type: "text", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    paid_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    provider_ref = table.Column<string>(type: "text", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sale_payments", x => x.id);
                    table.CheckConstraint("ck_sale_payments_amount_positive", "amount > 0");
                    table.CheckConstraint("ck_sale_payments_method_valid", "method IN ('pix','cash','card','transfer','boleto','other')");
                    table.ForeignKey(
                        name: "fk_sale_payments_cash_sessions_cash_session_id",
                        column: x => x.cash_session_id,
                        principalTable: "cash_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_sale_payments_sales_sale_id",
                        column: x => x.sale_id,
                        principalTable: "sales",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "sale_status_history",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    sale_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    from_status = table.Column<string>(type: "text", nullable: true),
                    to_status = table.Column<string>(type: "text", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: true),
                    changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    changed_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sale_status_history", x => x.id);
                    table.ForeignKey(
                        name: "fk_sale_status_history_sales_sale_id",
                        column: x => x.sale_id,
                        principalTable: "sales",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "security_policies",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    password_min_length = table.Column<int>(type: "integer", nullable: false, defaultValue: 8),
                    password_require_upper = table.Column<bool>(type: "boolean", nullable: false),
                    password_require_lower = table.Column<bool>(type: "boolean", nullable: false),
                    password_require_digit = table.Column<bool>(type: "boolean", nullable: false),
                    password_require_special = table.Column<bool>(type: "boolean", nullable: false),
                    password_expiry_days = table.Column<int>(type: "integer", nullable: true),
                    lockout_attempts = table.Column<int>(type: "integer", nullable: false, defaultValue: 10),
                    session_idle_minutes = table.Column<int>(type: "integer", nullable: true),
                    mfa_required = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_security_policies", x => x.tenant_id);
                });

            migrationBuilder.CreateTable(
                name: "user_permission_overrides",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    permission_id = table.Column<Guid>(type: "uuid", nullable: false),
                    access_mode = table.Column<string>(type: "text", nullable: false),
                    limit_value = table.Column<decimal>(type: "numeric", nullable: true),
                    limit_payload = table.Column<string>(type: "jsonb", nullable: true),
                    reason = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_permission_overrides", x => new { x.tenant_id, x.user_id, x.permission_id });
                    table.ForeignKey(
                        name: "FK_user_permission_overrides_permissions_permission_id",
                        column: x => x.permission_id,
                        principalTable: "permissions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_user_permission_overrides_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "user_scopes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    scope_type = table.Column<string>(type: "text", nullable: false),
                    scope_key = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false, defaultValue: "active"),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_scopes", x => x.id);
                    table.ForeignKey(
                        name: "FK_user_scopes_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "user_sessions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    refresh_token_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    last_seen_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ip = table.Column<string>(type: "text", nullable: true),
                    user_agent = table.Column<string>(type: "text", nullable: true),
                    device_name = table.Column<string>(type: "text", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_sessions", x => x.id);
                    table.ForeignKey(
                        name: "FK_user_sessions_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_users_tenant_locked",
                table: "users",
                columns: new[] { "tenant_id", "is_locked" });

            migrationBuilder.CreateIndex(
                name: "ix_users_tenant_status",
                table: "users",
                columns: new[] { "tenant_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_sales_tenant_id_status_created_at_desc",
                table: "sales",
                columns: new[] { "tenant_id", "status", "created_at" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_sales_amounts_nonnegative",
                table: "sales",
                sql: "subtotal_amount >= 0 AND discount_amount >= 0 AND total_amount >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_sales_status_valid",
                table: "sales",
                sql: "status IN ('draft','completed','cancelled')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_sales_type_valid",
                table: "sales",
                sql: "type IN ('sale','quote','consignment','conditional')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_sale_items_quantity_positive",
                table: "sale_items",
                sql: "quantity > 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_sale_items_totals_nonnegative",
                table: "sale_items",
                sql: "unit_price >= 0 AND line_total >= 0");

            migrationBuilder.CreateIndex(
                name: "ix_profiles_tenant_status",
                table: "profiles",
                columns: new[] { "tenant_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_permissions_module_resource",
                table: "permissions",
                columns: new[] { "module", "resource" });

            migrationBuilder.CreateIndex(
                name: "idx_customers_tenant_name_not_deleted",
                table: "customers",
                columns: new[] { "tenant_id", "name" },
                filter: "\"deleted_at\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_cash_registers_branch_id",
                table: "cash_registers",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_cash_registers_tenant_id_branch_id",
                table: "cash_registers",
                columns: new[] { "tenant_id", "branch_id" });

            migrationBuilder.CreateIndex(
                name: "ux_cash_registers_tenant_id_branch_id_code_active",
                table: "cash_registers",
                columns: new[] { "tenant_id", "branch_id", "code" },
                unique: true,
                filter: "deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_permission_change_logs_tenant_occurred_at",
                table: "permission_change_logs",
                columns: new[] { "tenant_id", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "IX_sale_payments_cash_session_id",
                table: "sale_payments",
                column: "cash_session_id");

            migrationBuilder.CreateIndex(
                name: "ix_sale_payments_sale_id",
                table: "sale_payments",
                column: "sale_id");

            migrationBuilder.CreateIndex(
                name: "ix_sale_payments_tenant_id_branch_id_paid_at_desc",
                table: "sale_payments",
                columns: new[] { "tenant_id", "branch_id", "paid_at" });

            migrationBuilder.CreateIndex(
                name: "ix_sale_payments_tenant_id_method_paid_at_desc",
                table: "sale_payments",
                columns: new[] { "tenant_id", "method", "paid_at" });

            migrationBuilder.CreateIndex(
                name: "ix_sale_status_history_sale_id_changed_at_desc",
                table: "sale_status_history",
                columns: new[] { "sale_id", "changed_at" });

            migrationBuilder.CreateIndex(
                name: "ix_sale_status_history_tenant_id_branch_id_changed_at_desc",
                table: "sale_status_history",
                columns: new[] { "tenant_id", "branch_id", "changed_at" });

            migrationBuilder.CreateIndex(
                name: "ix_user_permission_overrides_permission",
                table: "user_permission_overrides",
                columns: new[] { "tenant_id", "permission_id" });

            migrationBuilder.CreateIndex(
                name: "IX_user_permission_overrides_permission_id",
                table: "user_permission_overrides",
                column: "permission_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_permission_overrides_user",
                table: "user_permission_overrides",
                columns: new[] { "tenant_id", "user_id" });

            migrationBuilder.CreateIndex(
                name: "IX_user_permission_overrides_user_id",
                table: "user_permission_overrides",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_scopes_type_key",
                table: "user_scopes",
                columns: new[] { "tenant_id", "scope_type", "scope_key" });

            migrationBuilder.CreateIndex(
                name: "ix_user_scopes_user",
                table: "user_scopes",
                columns: new[] { "tenant_id", "user_id" });

            migrationBuilder.CreateIndex(
                name: "IX_user_scopes_user_id",
                table: "user_scopes",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_sessions_revoked",
                table: "user_sessions",
                columns: new[] { "tenant_id", "revoked_at" });

            migrationBuilder.CreateIndex(
                name: "ix_user_sessions_user",
                table: "user_sessions",
                columns: new[] { "tenant_id", "user_id" });

            migrationBuilder.CreateIndex(
                name: "IX_user_sessions_user_id",
                table: "user_sessions",
                column: "user_id");

            migrationBuilder.AddForeignKey(
                name: "FK_branches_tenants_tenant_id",
                table: "branches",
                column: "tenant_id",
                principalTable: "tenants",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_cash_movements_cash_sessions_cash_session_id",
                table: "cash_movements",
                column: "cash_session_id",
                principalTable: "cash_sessions",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_cash_sessions_branches_branch_id",
                table: "cash_sessions",
                column: "branch_id",
                principalTable: "branches",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_customer_change_requests_customers_customer_id",
                table: "customer_change_requests",
                column: "customer_id",
                principalTable: "customers",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_customers_insurances_insurance_id",
                table: "customers",
                column: "insurance_id",
                principalTable: "insurances",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_entity_attachments_attachments_attachment_id",
                table: "entity_attachments",
                column: "attachment_id",
                principalTable: "attachments",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_product_categories_product_categories_parent_id",
                table: "product_categories",
                column: "parent_id",
                principalTable: "product_categories",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_products_product_brands_brand_id",
                table: "products",
                column: "brand_id",
                principalTable: "product_brands",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_products_product_categories_category_id",
                table: "products",
                column: "category_id",
                principalTable: "product_categories",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_products_product_collections_collection_id",
                table: "products",
                column: "collection_id",
                principalTable: "product_collections",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_profile_permissions_permissions_permission_id",
                table: "profile_permissions",
                column: "permission_id",
                principalTable: "permissions",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_profile_permissions_profiles_profile_id",
                table: "profile_permissions",
                column: "profile_id",
                principalTable: "profiles",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_refresh_tokens_users_user_id",
                table: "refresh_tokens",
                column: "user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_sale_items_products_product_id",
                table: "sale_items",
                column: "product_id",
                principalTable: "products",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_sale_items_sales_sale_id",
                table: "sale_items",
                column: "sale_id",
                principalTable: "sales",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_sales_branches_branch_id",
                table: "sales",
                column: "branch_id",
                principalTable: "branches",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_sales_customers_customer_id",
                table: "sales",
                column: "customer_id",
                principalTable: "customers",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_sales_doctors_doctor_id",
                table: "sales",
                column: "doctor_id",
                principalTable: "doctors",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_sales_users_seller_user_id",
                table: "sales",
                column: "seller_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_user_profiles_profiles_profile_id",
                table: "user_profiles",
                column: "profile_id",
                principalTable: "profiles",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_user_profiles_users_user_id",
                table: "user_profiles",
                column: "user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_branches_tenants_tenant_id",
                table: "branches");

            migrationBuilder.DropForeignKey(
                name: "FK_cash_movements_cash_sessions_cash_session_id",
                table: "cash_movements");

            migrationBuilder.DropForeignKey(
                name: "FK_cash_sessions_branches_branch_id",
                table: "cash_sessions");

            migrationBuilder.DropForeignKey(
                name: "FK_customer_change_requests_customers_customer_id",
                table: "customer_change_requests");

            migrationBuilder.DropForeignKey(
                name: "FK_customers_insurances_insurance_id",
                table: "customers");

            migrationBuilder.DropForeignKey(
                name: "FK_entity_attachments_attachments_attachment_id",
                table: "entity_attachments");

            migrationBuilder.DropForeignKey(
                name: "FK_product_categories_product_categories_parent_id",
                table: "product_categories");

            migrationBuilder.DropForeignKey(
                name: "FK_products_product_brands_brand_id",
                table: "products");

            migrationBuilder.DropForeignKey(
                name: "FK_products_product_categories_category_id",
                table: "products");

            migrationBuilder.DropForeignKey(
                name: "FK_products_product_collections_collection_id",
                table: "products");

            migrationBuilder.DropForeignKey(
                name: "FK_profile_permissions_permissions_permission_id",
                table: "profile_permissions");

            migrationBuilder.DropForeignKey(
                name: "FK_profile_permissions_profiles_profile_id",
                table: "profile_permissions");

            migrationBuilder.DropForeignKey(
                name: "FK_refresh_tokens_users_user_id",
                table: "refresh_tokens");

            migrationBuilder.DropForeignKey(
                name: "fk_sale_items_products_product_id",
                table: "sale_items");

            migrationBuilder.DropForeignKey(
                name: "fk_sale_items_sales_sale_id",
                table: "sale_items");

            migrationBuilder.DropForeignKey(
                name: "fk_sales_branches_branch_id",
                table: "sales");

            migrationBuilder.DropForeignKey(
                name: "fk_sales_customers_customer_id",
                table: "sales");

            migrationBuilder.DropForeignKey(
                name: "fk_sales_doctors_doctor_id",
                table: "sales");

            migrationBuilder.DropForeignKey(
                name: "fk_sales_users_seller_user_id",
                table: "sales");

            migrationBuilder.DropForeignKey(
                name: "FK_user_profiles_profiles_profile_id",
                table: "user_profiles");

            migrationBuilder.DropForeignKey(
                name: "FK_user_profiles_users_user_id",
                table: "user_profiles");

            migrationBuilder.DropTable(
                name: "cash_registers");

            migrationBuilder.DropTable(
                name: "permission_change_logs");

            migrationBuilder.DropTable(
                name: "sale_payments");

            migrationBuilder.DropTable(
                name: "sale_status_history");

            migrationBuilder.DropTable(
                name: "security_policies");

            migrationBuilder.DropTable(
                name: "user_permission_overrides");

            migrationBuilder.DropTable(
                name: "user_scopes");

            migrationBuilder.DropTable(
                name: "user_sessions");

            migrationBuilder.DropIndex(
                name: "ix_users_tenant_locked",
                table: "users");

            migrationBuilder.DropIndex(
                name: "ix_users_tenant_status",
                table: "users");

            migrationBuilder.DropPrimaryKey(
                name: "pk_sales",
                table: "sales");

            migrationBuilder.DropIndex(
                name: "ix_sales_tenant_id_status_created_at_desc",
                table: "sales");

            migrationBuilder.DropCheckConstraint(
                name: "ck_sales_amounts_nonnegative",
                table: "sales");

            migrationBuilder.DropCheckConstraint(
                name: "ck_sales_status_valid",
                table: "sales");

            migrationBuilder.DropCheckConstraint(
                name: "ck_sales_type_valid",
                table: "sales");

            migrationBuilder.DropPrimaryKey(
                name: "pk_sale_items",
                table: "sale_items");

            migrationBuilder.DropCheckConstraint(
                name: "ck_sale_items_quantity_positive",
                table: "sale_items");

            migrationBuilder.DropCheckConstraint(
                name: "ck_sale_items_totals_nonnegative",
                table: "sale_items");

            migrationBuilder.DropIndex(
                name: "ix_profiles_tenant_status",
                table: "profiles");

            migrationBuilder.DropIndex(
                name: "ix_permissions_module_resource",
                table: "permissions");

            migrationBuilder.DropIndex(
                name: "idx_customers_tenant_name_not_deleted",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "avatar_url",
                table: "users");

            migrationBuilder.DropColumn(
                name: "cpf",
                table: "users");

            migrationBuilder.DropColumn(
                name: "department",
                table: "users");

            migrationBuilder.DropColumn(
                name: "display_name",
                table: "users");

            migrationBuilder.DropColumn(
                name: "internal_code",
                table: "users");

            migrationBuilder.DropColumn(
                name: "invalid_login_attempts",
                table: "users");

            migrationBuilder.DropColumn(
                name: "is_backoffice_user",
                table: "users");

            migrationBuilder.DropColumn(
                name: "is_locked",
                table: "users");

            migrationBuilder.DropColumn(
                name: "is_pdv_user",
                table: "users");

            migrationBuilder.DropColumn(
                name: "job_title",
                table: "users");

            migrationBuilder.DropColumn(
                name: "last_login_at",
                table: "users");

            migrationBuilder.DropColumn(
                name: "locked_reason",
                table: "users");

            migrationBuilder.DropColumn(
                name: "mfa_enabled",
                table: "users");

            migrationBuilder.DropColumn(
                name: "password_expires_at",
                table: "users");

            migrationBuilder.DropColumn(
                name: "phone",
                table: "users");

            migrationBuilder.DropColumn(
                name: "pin_hash",
                table: "users");

            migrationBuilder.DropColumn(
                name: "primary_branch_id",
                table: "users");

            migrationBuilder.DropColumn(
                name: "supervisor_code_hash",
                table: "users");

            migrationBuilder.DropColumn(
                name: "username",
                table: "users");

            migrationBuilder.DropColumn(
                name: "discount_amount",
                table: "sales");

            migrationBuilder.DropColumn(
                name: "notes",
                table: "sales");

            migrationBuilder.DropColumn(
                name: "sale_number",
                table: "sales");

            migrationBuilder.DropColumn(
                name: "sold_at",
                table: "sales");

            migrationBuilder.DropColumn(
                name: "subtotal_amount",
                table: "sales");

            migrationBuilder.DropColumn(
                name: "hierarchy_level",
                table: "profiles");

            migrationBuilder.DropColumn(
                name: "inherits_profile_id",
                table: "profiles");

            migrationBuilder.DropColumn(
                name: "is_system",
                table: "profiles");

            migrationBuilder.DropColumn(
                name: "notes",
                table: "profiles");

            migrationBuilder.DropColumn(
                name: "requires_approval_for_sensitive_actions",
                table: "profiles");

            migrationBuilder.DropColumn(
                name: "status",
                table: "profiles");

            migrationBuilder.DropColumn(
                name: "type",
                table: "profiles");

            migrationBuilder.DropColumn(
                name: "access_mode",
                table: "profile_permissions");

            migrationBuilder.DropColumn(
                name: "limit_payload",
                table: "profile_permissions");

            migrationBuilder.DropColumn(
                name: "limit_value",
                table: "profile_permissions");

            migrationBuilder.DropColumn(
                name: "action",
                table: "permissions");

            migrationBuilder.DropColumn(
                name: "display_name",
                table: "permissions");

            migrationBuilder.DropColumn(
                name: "module",
                table: "permissions");

            migrationBuilder.DropColumn(
                name: "resource",
                table: "permissions");

            migrationBuilder.DropColumn(
                name: "sort_order",
                table: "permissions");

            migrationBuilder.RenameColumn(
                name: "status",
                table: "users",
                newName: "Status");

            migrationBuilder.RenameColumn(
                name: "name",
                table: "users",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "email",
                table: "users",
                newName: "Email");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "users",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "updated_by",
                table: "users",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "updated_at",
                table: "users",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "tenant_id",
                table: "users",
                newName: "TenantId");

            migrationBuilder.RenameColumn(
                name: "password_hash",
                table: "users",
                newName: "PasswordHash");

            migrationBuilder.RenameColumn(
                name: "deleted_at",
                table: "users",
                newName: "DeletedAt");

            migrationBuilder.RenameColumn(
                name: "created_by",
                table: "users",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "created_at",
                table: "users",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "created_at",
                table: "user_profiles",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "profile_id",
                table: "user_profiles",
                newName: "ProfileId");

            migrationBuilder.RenameColumn(
                name: "user_id",
                table: "user_profiles",
                newName: "UserId");

            migrationBuilder.RenameColumn(
                name: "tenant_id",
                table: "user_profiles",
                newName: "TenantId");

            migrationBuilder.RenameIndex(
                name: "IX_user_profiles_user_id",
                table: "user_profiles",
                newName: "IX_user_profiles_UserId");

            migrationBuilder.RenameIndex(
                name: "IX_user_profiles_profile_id",
                table: "user_profiles",
                newName: "IX_user_profiles_ProfileId");

            migrationBuilder.RenameColumn(
                name: "status",
                table: "tenants",
                newName: "Status");

            migrationBuilder.RenameColumn(
                name: "name",
                table: "tenants",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "tenants",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "updated_at",
                table: "tenants",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "created_at",
                table: "tenants",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "tags",
                table: "suppliers",
                newName: "Tags");

            migrationBuilder.RenameColumn(
                name: "notes",
                table: "suppliers",
                newName: "Notes");

            migrationBuilder.RenameColumn(
                name: "name",
                table: "suppliers",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "document",
                table: "suppliers",
                newName: "Document");

            migrationBuilder.RenameColumn(
                name: "contact",
                table: "suppliers",
                newName: "Contact");

            migrationBuilder.RenameColumn(
                name: "address",
                table: "suppliers",
                newName: "Address");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "suppliers",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "updated_by",
                table: "suppliers",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "updated_at",
                table: "suppliers",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "tenant_id",
                table: "suppliers",
                newName: "TenantId");

            migrationBuilder.RenameColumn(
                name: "deleted_at",
                table: "suppliers",
                newName: "DeletedAt");

            migrationBuilder.RenameColumn(
                name: "created_by",
                table: "suppliers",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "created_at",
                table: "suppliers",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "type",
                table: "sales",
                newName: "Type");

            migrationBuilder.RenameColumn(
                name: "status",
                table: "sales",
                newName: "Status");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "sales",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "updated_by",
                table: "sales",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "updated_at",
                table: "sales",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "total_amount",
                table: "sales",
                newName: "TotalAmount");

            migrationBuilder.RenameColumn(
                name: "tenant_id",
                table: "sales",
                newName: "TenantId");

            migrationBuilder.RenameColumn(
                name: "seller_user_id",
                table: "sales",
                newName: "SellerUserId");

            migrationBuilder.RenameColumn(
                name: "doctor_id",
                table: "sales",
                newName: "DoctorId");

            migrationBuilder.RenameColumn(
                name: "deleted_at",
                table: "sales",
                newName: "DeletedAt");

            migrationBuilder.RenameColumn(
                name: "customer_id",
                table: "sales",
                newName: "CustomerId");

            migrationBuilder.RenameColumn(
                name: "created_by",
                table: "sales",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "created_at",
                table: "sales",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "branch_id",
                table: "sales",
                newName: "BranchId");

            migrationBuilder.RenameIndex(
                name: "ix_sales_tenant_id_created_at_desc",
                table: "sales",
                newName: "ix_sales_tenant_created_at_desc");

            migrationBuilder.RenameIndex(
                name: "ix_sales_tenant_id_branch_id_created_at_desc",
                table: "sales",
                newName: "ix_sales_tenant_branch_created_at");

            migrationBuilder.RenameIndex(
                name: "IX_sales_seller_user_id",
                table: "sales",
                newName: "IX_sales_SellerUserId");

            migrationBuilder.RenameIndex(
                name: "IX_sales_doctor_id",
                table: "sales",
                newName: "IX_sales_DoctorId");

            migrationBuilder.RenameIndex(
                name: "IX_sales_customer_id",
                table: "sales",
                newName: "IX_sales_CustomerId");

            migrationBuilder.RenameIndex(
                name: "IX_sales_branch_id",
                table: "sales",
                newName: "IX_sales_BranchId");

            migrationBuilder.RenameColumn(
                name: "quantity",
                table: "sale_items",
                newName: "Quantity");

            migrationBuilder.RenameColumn(
                name: "description",
                table: "sale_items",
                newName: "Description");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "sale_items",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "updated_by",
                table: "sale_items",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "updated_at",
                table: "sale_items",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "unit_price",
                table: "sale_items",
                newName: "UnitPrice");

            migrationBuilder.RenameColumn(
                name: "tenant_id",
                table: "sale_items",
                newName: "TenantId");

            migrationBuilder.RenameColumn(
                name: "sale_id",
                table: "sale_items",
                newName: "SaleId");

            migrationBuilder.RenameColumn(
                name: "product_id",
                table: "sale_items",
                newName: "ProductId");

            migrationBuilder.RenameColumn(
                name: "line_total",
                table: "sale_items",
                newName: "LineTotal");

            migrationBuilder.RenameColumn(
                name: "deleted_at",
                table: "sale_items",
                newName: "DeletedAt");

            migrationBuilder.RenameColumn(
                name: "created_by",
                table: "sale_items",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "created_at",
                table: "sale_items",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "branch_id",
                table: "sale_items",
                newName: "BranchId");

            migrationBuilder.RenameIndex(
                name: "ix_sale_items_tenant_id_product_id",
                table: "sale_items",
                newName: "ix_sale_items_tenant_product");

            migrationBuilder.RenameIndex(
                name: "ix_sale_items_tenant_id_branch_id",
                table: "sale_items",
                newName: "ix_sale_items_tenant_branch");

            migrationBuilder.RenameIndex(
                name: "IX_sale_items_product_id",
                table: "sale_items",
                newName: "IX_sale_items_ProductId");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "refresh_tokens",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "user_id",
                table: "refresh_tokens",
                newName: "UserId");

            migrationBuilder.RenameColumn(
                name: "token_hash",
                table: "refresh_tokens",
                newName: "TokenHash");

            migrationBuilder.RenameColumn(
                name: "tenant_id",
                table: "refresh_tokens",
                newName: "TenantId");

            migrationBuilder.RenameColumn(
                name: "revoked_at",
                table: "refresh_tokens",
                newName: "RevokedAt");

            migrationBuilder.RenameColumn(
                name: "expires_at",
                table: "refresh_tokens",
                newName: "ExpiresAt");

            migrationBuilder.RenameColumn(
                name: "created_at",
                table: "refresh_tokens",
                newName: "CreatedAt");

            migrationBuilder.RenameIndex(
                name: "IX_refresh_tokens_user_id",
                table: "refresh_tokens",
                newName: "IX_refresh_tokens_UserId");

            migrationBuilder.RenameColumn(
                name: "name",
                table: "profiles",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "description",
                table: "profiles",
                newName: "Description");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "profiles",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "updated_at",
                table: "profiles",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "tenant_id",
                table: "profiles",
                newName: "TenantId");

            migrationBuilder.RenameColumn(
                name: "created_at",
                table: "profiles",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "permission_id",
                table: "profile_permissions",
                newName: "PermissionId");

            migrationBuilder.RenameColumn(
                name: "profile_id",
                table: "profile_permissions",
                newName: "ProfileId");

            migrationBuilder.RenameColumn(
                name: "tenant_id",
                table: "profile_permissions",
                newName: "TenantId");

            migrationBuilder.RenameIndex(
                name: "IX_profile_permissions_profile_id",
                table: "profile_permissions",
                newName: "IX_profile_permissions_ProfileId");

            migrationBuilder.RenameIndex(
                name: "IX_profile_permissions_permission_id",
                table: "profile_permissions",
                newName: "IX_profile_permissions_PermissionId");

            migrationBuilder.RenameColumn(
                name: "status",
                table: "products",
                newName: "Status");

            migrationBuilder.RenameColumn(
                name: "sku",
                table: "products",
                newName: "Sku");

            migrationBuilder.RenameColumn(
                name: "price",
                table: "products",
                newName: "Price");

            migrationBuilder.RenameColumn(
                name: "name",
                table: "products",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "description",
                table: "products",
                newName: "Description");

            migrationBuilder.RenameColumn(
                name: "cost",
                table: "products",
                newName: "Cost");

            migrationBuilder.RenameColumn(
                name: "attributes",
                table: "products",
                newName: "Attributes");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "products",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "updated_by",
                table: "products",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "updated_at",
                table: "products",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "tenant_id",
                table: "products",
                newName: "TenantId");

            migrationBuilder.RenameColumn(
                name: "tax_profile",
                table: "products",
                newName: "TaxProfile");

            migrationBuilder.RenameColumn(
                name: "stock_control",
                table: "products",
                newName: "StockControl");

            migrationBuilder.RenameColumn(
                name: "deleted_at",
                table: "products",
                newName: "DeletedAt");

            migrationBuilder.RenameColumn(
                name: "created_by",
                table: "products",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "created_at",
                table: "products",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "collection_id",
                table: "products",
                newName: "CollectionId");

            migrationBuilder.RenameColumn(
                name: "category_id",
                table: "products",
                newName: "CategoryId");

            migrationBuilder.RenameColumn(
                name: "brand_id",
                table: "products",
                newName: "BrandId");

            migrationBuilder.RenameIndex(
                name: "IX_products_collection_id",
                table: "products",
                newName: "IX_products_CollectionId");

            migrationBuilder.RenameIndex(
                name: "IX_products_category_id",
                table: "products",
                newName: "IX_products_CategoryId");

            migrationBuilder.RenameIndex(
                name: "IX_products_brand_id",
                table: "products",
                newName: "IX_products_BrandId");

            migrationBuilder.RenameColumn(
                name: "name",
                table: "product_collections",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "product_collections",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "updated_by",
                table: "product_collections",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "updated_at",
                table: "product_collections",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "tenant_id",
                table: "product_collections",
                newName: "TenantId");

            migrationBuilder.RenameColumn(
                name: "deleted_at",
                table: "product_collections",
                newName: "DeletedAt");

            migrationBuilder.RenameColumn(
                name: "created_by",
                table: "product_collections",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "created_at",
                table: "product_collections",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "name",
                table: "product_categories",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "product_categories",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "updated_by",
                table: "product_categories",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "updated_at",
                table: "product_categories",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "tenant_id",
                table: "product_categories",
                newName: "TenantId");

            migrationBuilder.RenameColumn(
                name: "parent_id",
                table: "product_categories",
                newName: "ParentId");

            migrationBuilder.RenameColumn(
                name: "deleted_at",
                table: "product_categories",
                newName: "DeletedAt");

            migrationBuilder.RenameColumn(
                name: "created_by",
                table: "product_categories",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "created_at",
                table: "product_categories",
                newName: "CreatedAt");

            migrationBuilder.RenameIndex(
                name: "IX_product_categories_parent_id",
                table: "product_categories",
                newName: "IX_product_categories_ParentId");

            migrationBuilder.RenameColumn(
                name: "name",
                table: "product_brands",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "product_brands",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "updated_by",
                table: "product_brands",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "updated_at",
                table: "product_brands",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "tenant_id",
                table: "product_brands",
                newName: "TenantId");

            migrationBuilder.RenameColumn(
                name: "deleted_at",
                table: "product_brands",
                newName: "DeletedAt");

            migrationBuilder.RenameColumn(
                name: "created_by",
                table: "product_brands",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "created_at",
                table: "product_brands",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "description",
                table: "permissions",
                newName: "Description");

            migrationBuilder.RenameColumn(
                name: "code",
                table: "permissions",
                newName: "Code");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "permissions",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "tags",
                table: "laboratories",
                newName: "Tags");

            migrationBuilder.RenameColumn(
                name: "notes",
                table: "laboratories",
                newName: "Notes");

            migrationBuilder.RenameColumn(
                name: "name",
                table: "laboratories",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "contact",
                table: "laboratories",
                newName: "Contact");

            migrationBuilder.RenameColumn(
                name: "address",
                table: "laboratories",
                newName: "Address");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "laboratories",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "updated_by",
                table: "laboratories",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "updated_at",
                table: "laboratories",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "tenant_id",
                table: "laboratories",
                newName: "TenantId");

            migrationBuilder.RenameColumn(
                name: "deleted_at",
                table: "laboratories",
                newName: "DeletedAt");

            migrationBuilder.RenameColumn(
                name: "created_by",
                table: "laboratories",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "created_at",
                table: "laboratories",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "tags",
                table: "insurances",
                newName: "Tags");

            migrationBuilder.RenameColumn(
                name: "notes",
                table: "insurances",
                newName: "Notes");

            migrationBuilder.RenameColumn(
                name: "name",
                table: "insurances",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "contact",
                table: "insurances",
                newName: "Contact");

            migrationBuilder.RenameColumn(
                name: "address",
                table: "insurances",
                newName: "Address");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "insurances",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "updated_by",
                table: "insurances",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "updated_at",
                table: "insurances",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "tenant_id",
                table: "insurances",
                newName: "TenantId");

            migrationBuilder.RenameColumn(
                name: "deleted_at",
                table: "insurances",
                newName: "DeletedAt");

            migrationBuilder.RenameColumn(
                name: "created_by",
                table: "insurances",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "created_at",
                table: "insurances",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "created_at",
                table: "entity_attachments",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "entity_id",
                table: "entity_attachments",
                newName: "EntityId");

            migrationBuilder.RenameColumn(
                name: "entity_type",
                table: "entity_attachments",
                newName: "EntityType");

            migrationBuilder.RenameColumn(
                name: "attachment_id",
                table: "entity_attachments",
                newName: "AttachmentId");

            migrationBuilder.RenameColumn(
                name: "tenant_id",
                table: "entity_attachments",
                newName: "TenantId");

            migrationBuilder.RenameIndex(
                name: "IX_entity_attachments_attachment_id",
                table: "entity_attachments",
                newName: "IX_entity_attachments_AttachmentId");

            migrationBuilder.RenameColumn(
                name: "tags",
                table: "doctors",
                newName: "Tags");

            migrationBuilder.RenameColumn(
                name: "specialty",
                table: "doctors",
                newName: "Specialty");

            migrationBuilder.RenameColumn(
                name: "phone",
                table: "doctors",
                newName: "Phone");

            migrationBuilder.RenameColumn(
                name: "notes",
                table: "doctors",
                newName: "Notes");

            migrationBuilder.RenameColumn(
                name: "name",
                table: "doctors",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "email",
                table: "doctors",
                newName: "Email");

            migrationBuilder.RenameColumn(
                name: "crm",
                table: "doctors",
                newName: "Crm");

            migrationBuilder.RenameColumn(
                name: "cpf",
                table: "doctors",
                newName: "Cpf");

            migrationBuilder.RenameColumn(
                name: "address",
                table: "doctors",
                newName: "Address");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "doctors",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "updated_by",
                table: "doctors",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "updated_at",
                table: "doctors",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "tenant_id",
                table: "doctors",
                newName: "TenantId");

            migrationBuilder.RenameColumn(
                name: "deleted_at",
                table: "doctors",
                newName: "DeletedAt");

            migrationBuilder.RenameColumn(
                name: "created_by",
                table: "doctors",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "created_at",
                table: "doctors",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "whatsapp",
                table: "customers",
                newName: "Whatsapp");

            migrationBuilder.RenameColumn(
                name: "tags",
                table: "customers",
                newName: "Tags");

            migrationBuilder.RenameColumn(
                name: "rg",
                table: "customers",
                newName: "Rg");

            migrationBuilder.RenameColumn(
                name: "phone",
                table: "customers",
                newName: "Phone");

            migrationBuilder.RenameColumn(
                name: "notes",
                table: "customers",
                newName: "Notes");

            migrationBuilder.RenameColumn(
                name: "name",
                table: "customers",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "gender",
                table: "customers",
                newName: "Gender");

            migrationBuilder.RenameColumn(
                name: "email",
                table: "customers",
                newName: "Email");

            migrationBuilder.RenameColumn(
                name: "cpf",
                table: "customers",
                newName: "Cpf");

            migrationBuilder.RenameColumn(
                name: "address",
                table: "customers",
                newName: "Address");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "customers",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "updated_by",
                table: "customers",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "updated_at",
                table: "customers",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "tenant_id",
                table: "customers",
                newName: "TenantId");

            migrationBuilder.RenameColumn(
                name: "origin_branch_id",
                table: "customers",
                newName: "OriginBranchId");

            migrationBuilder.RenameColumn(
                name: "insurance_id",
                table: "customers",
                newName: "InsuranceId");

            migrationBuilder.RenameColumn(
                name: "deleted_at",
                table: "customers",
                newName: "DeletedAt");

            migrationBuilder.RenameColumn(
                name: "customer_type",
                table: "customers",
                newName: "CustomerType");

            migrationBuilder.RenameColumn(
                name: "created_by",
                table: "customers",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "created_at",
                table: "customers",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "birth_date",
                table: "customers",
                newName: "BirthDate");

            migrationBuilder.RenameIndex(
                name: "IX_customers_insurance_id",
                table: "customers",
                newName: "IX_customers_InsuranceId");

            migrationBuilder.RenameColumn(
                name: "status",
                table: "customer_change_requests",
                newName: "Status");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "customer_change_requests",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "tenant_id",
                table: "customer_change_requests",
                newName: "TenantId");

            migrationBuilder.RenameColumn(
                name: "reviewed_by",
                table: "customer_change_requests",
                newName: "ReviewedBy");

            migrationBuilder.RenameColumn(
                name: "reviewed_at",
                table: "customer_change_requests",
                newName: "ReviewedAt");

            migrationBuilder.RenameColumn(
                name: "review_notes",
                table: "customer_change_requests",
                newName: "ReviewNotes");

            migrationBuilder.RenameColumn(
                name: "requested_changes",
                table: "customer_change_requests",
                newName: "RequestedChanges");

            migrationBuilder.RenameColumn(
                name: "requested_by",
                table: "customer_change_requests",
                newName: "RequestedBy");

            migrationBuilder.RenameColumn(
                name: "requested_at",
                table: "customer_change_requests",
                newName: "RequestedAt");

            migrationBuilder.RenameColumn(
                name: "customer_id",
                table: "customer_change_requests",
                newName: "CustomerId");

            migrationBuilder.RenameIndex(
                name: "IX_customer_change_requests_customer_id",
                table: "customer_change_requests",
                newName: "IX_customer_change_requests_CustomerId");

            migrationBuilder.RenameColumn(
                name: "status",
                table: "cash_sessions",
                newName: "Status");

            migrationBuilder.RenameColumn(
                name: "shift",
                table: "cash_sessions",
                newName: "Shift");

            migrationBuilder.RenameColumn(
                name: "notes",
                table: "cash_sessions",
                newName: "Notes");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "cash_sessions",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "tenant_id",
                table: "cash_sessions",
                newName: "TenantId");

            migrationBuilder.RenameColumn(
                name: "operator_user_id",
                table: "cash_sessions",
                newName: "OperatorUserId");

            migrationBuilder.RenameColumn(
                name: "operator_name",
                table: "cash_sessions",
                newName: "OperatorName");

            migrationBuilder.RenameColumn(
                name: "opening_amount",
                table: "cash_sessions",
                newName: "OpeningAmount");

            migrationBuilder.RenameColumn(
                name: "opened_by",
                table: "cash_sessions",
                newName: "OpenedBy");

            migrationBuilder.RenameColumn(
                name: "opened_at",
                table: "cash_sessions",
                newName: "OpenedAt");

            migrationBuilder.RenameColumn(
                name: "initial_by_method_cents",
                table: "cash_sessions",
                newName: "InitialByMethodCents");

            migrationBuilder.RenameColumn(
                name: "closing_amount",
                table: "cash_sessions",
                newName: "ClosingAmount");

            migrationBuilder.RenameColumn(
                name: "closed_by",
                table: "cash_sessions",
                newName: "ClosedBy");

            migrationBuilder.RenameColumn(
                name: "closed_at",
                table: "cash_sessions",
                newName: "ClosedAt");

            migrationBuilder.RenameColumn(
                name: "cash_label",
                table: "cash_sessions",
                newName: "CashLabel");

            migrationBuilder.RenameColumn(
                name: "cash_id",
                table: "cash_sessions",
                newName: "CashId");

            migrationBuilder.RenameColumn(
                name: "branch_id",
                table: "cash_sessions",
                newName: "BranchId");

            migrationBuilder.RenameIndex(
                name: "IX_cash_sessions_branch_id",
                table: "cash_sessions",
                newName: "IX_cash_sessions_BranchId");

            migrationBuilder.RenameColumn(
                name: "type",
                table: "cash_movements",
                newName: "Type");

            migrationBuilder.RenameColumn(
                name: "description",
                table: "cash_movements",
                newName: "Description");

            migrationBuilder.RenameColumn(
                name: "amount",
                table: "cash_movements",
                newName: "Amount");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "cash_movements",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "tenant_id",
                table: "cash_movements",
                newName: "TenantId");

            migrationBuilder.RenameColumn(
                name: "payment_method",
                table: "cash_movements",
                newName: "PaymentMethod");

            migrationBuilder.RenameColumn(
                name: "created_by",
                table: "cash_movements",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "created_at",
                table: "cash_movements",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "cash_session_id",
                table: "cash_movements",
                newName: "CashSessionId");

            migrationBuilder.RenameColumn(
                name: "branch_id",
                table: "cash_movements",
                newName: "BranchId");

            migrationBuilder.RenameIndex(
                name: "IX_cash_movements_cash_session_id",
                table: "cash_movements",
                newName: "IX_cash_movements_CashSessionId");

            migrationBuilder.RenameColumn(
                name: "name",
                table: "branches",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "code",
                table: "branches",
                newName: "Code");

            migrationBuilder.RenameColumn(
                name: "address",
                table: "branches",
                newName: "Address");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "branches",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "updated_at",
                table: "branches",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "tenant_id",
                table: "branches",
                newName: "TenantId");

            migrationBuilder.RenameColumn(
                name: "deleted_at",
                table: "branches",
                newName: "DeletedAt");

            migrationBuilder.RenameColumn(
                name: "created_at",
                table: "branches",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "metadata",
                table: "audit_events",
                newName: "Metadata");

            migrationBuilder.RenameColumn(
                name: "action",
                table: "audit_events",
                newName: "Action");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "audit_events",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "tenant_id",
                table: "audit_events",
                newName: "TenantId");

            migrationBuilder.RenameColumn(
                name: "occurred_at",
                table: "audit_events",
                newName: "OccurredAt");

            migrationBuilder.RenameColumn(
                name: "entity_type",
                table: "audit_events",
                newName: "EntityType");

            migrationBuilder.RenameColumn(
                name: "entity_id",
                table: "audit_events",
                newName: "EntityId");

            migrationBuilder.RenameColumn(
                name: "actor_user_id",
                table: "audit_events",
                newName: "ActorUserId");

            migrationBuilder.RenameColumn(
                name: "checksum",
                table: "attachments",
                newName: "Checksum");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "attachments",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "tenant_id",
                table: "attachments",
                newName: "TenantId");

            migrationBuilder.RenameColumn(
                name: "storage_provider",
                table: "attachments",
                newName: "StorageProvider");

            migrationBuilder.RenameColumn(
                name: "storage_key",
                table: "attachments",
                newName: "StorageKey");

            migrationBuilder.RenameColumn(
                name: "size_bytes",
                table: "attachments",
                newName: "SizeBytes");

            migrationBuilder.RenameColumn(
                name: "file_name",
                table: "attachments",
                newName: "FileName");

            migrationBuilder.RenameColumn(
                name: "created_by",
                table: "attachments",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "created_at",
                table: "attachments",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "content_type",
                table: "attachments",
                newName: "ContentType");

            migrationBuilder.AddPrimaryKey(
                name: "PK_sales",
                table: "sales",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_sale_items",
                table: "sale_items",
                column: "Id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_sales_status",
                table: "sales",
                sql: "\"Status\" IN ('draft', 'completed', 'cancelled')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_sales_type",
                table: "sales",
                sql: "\"Type\" IN ('sale', 'quote', 'consignment')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_sale_items_qty_positive",
                table: "sale_items",
                sql: "\"Quantity\" > 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_sale_items_totals_nonnegative",
                table: "sale_items",
                sql: "\"UnitPrice\" >= 0 AND \"LineTotal\" >= 0");

            migrationBuilder.AddForeignKey(
                name: "FK_branches_tenants_TenantId",
                table: "branches",
                column: "TenantId",
                principalTable: "tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_cash_movements_cash_sessions_CashSessionId",
                table: "cash_movements",
                column: "CashSessionId",
                principalTable: "cash_sessions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_cash_sessions_branches_BranchId",
                table: "cash_sessions",
                column: "BranchId",
                principalTable: "branches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_customer_change_requests_customers_CustomerId",
                table: "customer_change_requests",
                column: "CustomerId",
                principalTable: "customers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_customers_insurances_InsuranceId",
                table: "customers",
                column: "InsuranceId",
                principalTable: "insurances",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_entity_attachments_attachments_AttachmentId",
                table: "entity_attachments",
                column: "AttachmentId",
                principalTable: "attachments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_product_categories_product_categories_ParentId",
                table: "product_categories",
                column: "ParentId",
                principalTable: "product_categories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_products_product_brands_BrandId",
                table: "products",
                column: "BrandId",
                principalTable: "product_brands",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_products_product_categories_CategoryId",
                table: "products",
                column: "CategoryId",
                principalTable: "product_categories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_products_product_collections_CollectionId",
                table: "products",
                column: "CollectionId",
                principalTable: "product_collections",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_profile_permissions_permissions_PermissionId",
                table: "profile_permissions",
                column: "PermissionId",
                principalTable: "permissions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_profile_permissions_profiles_ProfileId",
                table: "profile_permissions",
                column: "ProfileId",
                principalTable: "profiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_refresh_tokens_users_UserId",
                table: "refresh_tokens",
                column: "UserId",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_sale_items_products_ProductId",
                table: "sale_items",
                column: "ProductId",
                principalTable: "products",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_sale_items_sales_SaleId",
                table: "sale_items",
                column: "SaleId",
                principalTable: "sales",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_sales_branches_BranchId",
                table: "sales",
                column: "BranchId",
                principalTable: "branches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_sales_customers_CustomerId",
                table: "sales",
                column: "CustomerId",
                principalTable: "customers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_sales_doctors_DoctorId",
                table: "sales",
                column: "DoctorId",
                principalTable: "doctors",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_sales_users_SellerUserId",
                table: "sales",
                column: "SellerUserId",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_user_profiles_profiles_ProfileId",
                table: "user_profiles",
                column: "ProfileId",
                principalTable: "profiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_user_profiles_users_UserId",
                table: "user_profiles",
                column: "UserId",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
#endif
