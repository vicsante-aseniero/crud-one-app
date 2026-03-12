-- =============================================
-- CrudBlogDb Microservices Schema
-- Creates tables for Identity and Contract services
-- =============================================

USE CrudBlogDb;
GO

-- =============================================
-- Identity Service Tables
-- =============================================

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Users')
BEGIN
    CREATE TABLE dbo.Users (
        Id              UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
        Username        NVARCHAR(100)    NOT NULL,
        Email           NVARCHAR(256)    NOT NULL,
        FirstName       NVARCHAR(100)    NOT NULL,
        LastName        NVARCHAR(100)    NOT NULL,
        PasswordHash    VARBINARY(MAX)   NOT NULL,
        PasswordSalt    VARBINARY(MAX)   NOT NULL,
        Role            INT              NOT NULL DEFAULT 0,
        IsActive        BIT              NOT NULL DEFAULT 1,
        CreatedAt       DATETIME2        NOT NULL DEFAULT GETUTCDATE(),
        UpdatedAt       DATETIME2        NULL,
        CreatedBy       NVARCHAR(256)    NULL,
        UpdatedBy       NVARCHAR(256)    NULL,
        CONSTRAINT UQ_Users_Email UNIQUE (Email),
        CONSTRAINT UQ_Users_Username UNIQUE (Username)
    );

    CREATE INDEX IX_Users_Email ON dbo.Users(Email);
    CREATE INDEX IX_Users_Username ON dbo.Users(Username);
    
    PRINT 'Created table: Users';
END
GO

-- =============================================
-- Contract Service Tables
-- =============================================

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Addresses')
BEGIN
    CREATE TABLE dbo.Addresses (
        Id              UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
        UserId          UNIQUEIDENTIFIER NOT NULL,
        Street          NVARCHAR(500)    NOT NULL,
        City            NVARCHAR(200)    NOT NULL,
        State           NVARCHAR(100)    NOT NULL,
        ZipCode         NVARCHAR(20)     NOT NULL,
        Country         NVARCHAR(100)    NOT NULL,
        Type            INT              NOT NULL DEFAULT 0,
        IsPrimary       BIT              NOT NULL DEFAULT 0,
        CreatedAt       DATETIME2        NOT NULL DEFAULT GETUTCDATE(),
        UpdatedAt       DATETIME2        NULL,
        CreatedBy       NVARCHAR(256)    NULL,
        UpdatedBy       NVARCHAR(256)    NULL
    );

    CREATE INDEX IX_Addresses_UserId ON dbo.Addresses(UserId);
    
    PRINT 'Created table: Addresses';
END
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Phones')
BEGIN
    CREATE TABLE dbo.Phones (
        Id              UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
        UserId          UNIQUEIDENTIFIER NOT NULL,
        Number          NVARCHAR(50)     NOT NULL,
        CountryCode     NVARCHAR(10)     NOT NULL DEFAULT '+1',
        Type            INT              NOT NULL DEFAULT 0,
        IsPrimary       BIT              NOT NULL DEFAULT 0,
        CreatedAt       DATETIME2        NOT NULL DEFAULT GETUTCDATE(),
        UpdatedAt       DATETIME2        NULL,
        CreatedBy       NVARCHAR(256)    NULL,
        UpdatedBy       NVARCHAR(256)    NULL
    );

    CREATE INDEX IX_Phones_UserId ON dbo.Phones(UserId);
    
    PRINT 'Created table: Phones';
END
GO

PRINT 'Microservices schema setup complete.';
GO
