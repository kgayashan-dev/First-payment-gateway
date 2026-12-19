-- Run this script against PaymentGatewayDb (or let Program.cs / sqlcmd run it).
-- It creates the tables (dropping old EF/Stripe tables if present) and all Stored Procedures.

IF OBJECT_ID('dbo.Orders', 'U') IS NOT NULL AND COL_LENGTH('dbo.Orders', 'PayHerePaymentId') IS NULL
    DROP TABLE dbo.Orders;
GO

IF OBJECT_ID('dbo.WebhookEvents', 'U') IS NOT NULL AND COL_LENGTH('dbo.WebhookEvents', 'GatewayEventKey') IS NULL
    DROP TABLE dbo.WebhookEvents;
GO

IF OBJECT_ID('dbo.Products', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Products (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Name NVARCHAR(150) NOT NULL,
        Description NVARCHAR(500) NOT NULL,
        PriceCents BIGINT NOT NULL,
        Currency NVARCHAR(10) NOT NULL
    );

    INSERT INTO dbo.Products (Name, Description, PriceCents, Currency) VALUES
    (N'Starter Plan', N'Essential access for individual developers.', 150000, N'LKR'),
    (N'Pro Plan', N'Priority support, webhooks, and team seats.', 450000, N'LKR'),
    (N'Enterprise Audit', N'Full architecture review and dedicated SLA.', 1500000, N'LKR');
END
GO

IF OBJECT_ID('dbo.Orders', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Orders (
        Id UNIQUEIDENTIFIER PRIMARY KEY,
        ProductId INT NOT NULL FOREIGN KEY REFERENCES dbo.Products(Id),
        Quantity INT NOT NULL,
        AmountCents BIGINT NOT NULL,
        Currency NVARCHAR(10) NOT NULL,
        Status NVARCHAR(20) NOT NULL,
        PayHerePaymentId NVARCHAR(100) NULL,
        CreatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        PaidAtUtc DATETIME2 NULL
    );
END
GO

IF OBJECT_ID('dbo.WebhookEvents', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.WebhookEvents (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        GatewayEventKey NVARCHAR(200) NOT NULL UNIQUE,
        StatusCode NVARCHAR(20) NOT NULL,
        ProcessedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
    );
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_GetProducts
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, Name, Description, PriceCents, Currency
    FROM dbo.Products
    ORDER BY PriceCents ASC;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_GetProductById
    @ProductId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, Name, Description, PriceCents, Currency
    FROM dbo.Products
    WHERE Id = @ProductId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_CreateOrder
    @OrderId UNIQUEIDENTIFIER,
    @ProductId INT,
    @Quantity INT,
    @AmountCents BIGINT,
    @Currency NVARCHAR(10)
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.Orders (Id, ProductId, Quantity, AmountCents, Currency, Status, CreatedAtUtc)
    VALUES (@OrderId, @ProductId, @Quantity, @AmountCents, @Currency, N'PENDING', SYSUTCDATETIME());
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_GetOrderById
    @OrderId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        o.Id,
        o.Status,
        o.AmountCents,
        o.Currency,
        o.Quantity,
        o.PayHerePaymentId,
        o.CreatedAtUtc,
        o.PaidAtUtc,
        p.Name AS ProductName
    FROM dbo.Orders o
    INNER JOIN dbo.Products p ON p.Id = o.ProductId
    WHERE o.Id = @OrderId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_ProcessPayHereWebhook
    @GatewayEventKey NVARCHAR(200),
    @OrderId UNIQUEIDENTIFIER,
    @PaymentId NVARCHAR(100),
    @StatusCode NVARCHAR(20),
    @IsDuplicate BIT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    IF EXISTS (SELECT 1 FROM dbo.WebhookEvents WHERE GatewayEventKey = @GatewayEventKey)
    BEGIN
        SET @IsDuplicate = 1;
        COMMIT TRANSACTION;
        RETURN;
    END

    SET @IsDuplicate = 0;

    INSERT INTO dbo.WebhookEvents (GatewayEventKey, StatusCode, ProcessedAtUtc)
    VALUES (@GatewayEventKey, @StatusCode, SYSUTCDATETIME());

    IF @StatusCode = N'2'
    BEGIN
        UPDATE dbo.Orders
        SET Status = N'PAID',
            PayHerePaymentId = @PaymentId,
            PaidAtUtc = SYSUTCDATETIME()
        WHERE Id = @OrderId AND Status <> N'PAID';
    END
    ELSE IF @StatusCode = N'-1'
    BEGIN
        UPDATE dbo.Orders
        SET Status = N'CANCELLED'
        WHERE Id = @OrderId AND Status = N'PENDING';
    END
    ELSE IF @StatusCode IN (N'-2', N'-3')
    BEGIN
        UPDATE dbo.Orders
        SET Status = N'FAILED'
        WHERE Id = @OrderId AND Status <> N'PAID';
    END

    COMMIT TRANSACTION;
END
GO
