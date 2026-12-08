using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtemisBankingPro.Infrastructure.Identity.Migrations
{
    /// <inheritdoc />
    /// <remarks>
    /// La tabla UserActionTokens ya la crea AddUserActionTokensTable. Esta migración queda como respaldo:
    /// solo la crea si no existe, de modo que funcione tanto en una base de datos nueva (todas las migraciones
    /// en orden) como en una que ya la tenga.
    /// </remarks>
    public partial class Revision : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF OBJECT_ID(N'[Identity].[UserActionTokens]', N'U') IS NULL
BEGIN
    CREATE TABLE [Identity].[UserActionTokens] (
        [Id] int NOT NULL IDENTITY(1, 1),
        [UserId] nvarchar(450) NOT NULL,
        [Type] nvarchar(30) NOT NULL,
        [TokenHash] nchar(64) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [ExpiresAt] datetime2 NULL,
        [UsedAt] datetime2 NULL,
        [RevokedAt] datetime2 NULL,
        CONSTRAINT [PK_UserActionTokens] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_UserActionTokens_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Identity].[Users] ([Id]) ON DELETE CASCADE
    );
    CREATE UNIQUE INDEX [IX_UserActionTokens_TokenHash] ON [Identity].[UserActionTokens] ([TokenHash]);
    CREATE INDEX [IX_UserActionTokens_UserId_Type] ON [Identity].[UserActionTokens] ([UserId], [Type]);
END");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // La tabla la elimina AddUserActionTokensTable al revertirse.
        }
    }
}
