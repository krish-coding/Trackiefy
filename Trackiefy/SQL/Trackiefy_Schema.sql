-- ============================================================
-- TRACKIEFY: Precision Tracking for Smarter Institutions
-- Database Schema, Stored Procedures & Seed Data
-- SQL Server 2019+ / LocalDB Compatible
-- ============================================================

-- Create the database (skip if using an existing DB)
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'TrackiefyDB')
BEGIN
    CREATE DATABASE TrackiefyDB;
END
GO

USE TrackiefyDB;
GO

-- ============================================================
-- 1. TABLES
-- ============================================================

-- ----- Roles -----
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Roles')
BEGIN
    CREATE TABLE Roles (
        RoleId      INT IDENTITY(1,1) PRIMARY KEY,
        RoleName    VARCHAR(50)  NOT NULL UNIQUE
    );
END
GO

-- ----- Departments -----
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Departments')
BEGIN
    CREATE TABLE Departments (
        DepartmentId    INT IDENTITY(1,1) PRIMARY KEY,
        DepartmentName  VARCHAR(100) NOT NULL,
        DepartmentCode  VARCHAR(20)  NOT NULL UNIQUE,
        IsActive        BIT          NOT NULL DEFAULT 1,
        CreatedAt       DATETIME     NOT NULL DEFAULT GETDATE()
    );
END
GO

-- ----- Categories -----
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Categories')
BEGIN
    CREATE TABLE Categories (
        CategoryId   INT IDENTITY(1,1) PRIMARY KEY,
        CategoryName VARCHAR(100) NOT NULL UNIQUE,
        Description  VARCHAR(500) NULL
    );
END
GO

-- ----- Users -----
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Users')
BEGIN
    CREATE TABLE Users (
        UserId       INT IDENTITY(1,1) PRIMARY KEY,
        Username     VARCHAR(100) NOT NULL UNIQUE,
        PasswordHash VARCHAR(256) NOT NULL,
        FullName     VARCHAR(200) NOT NULL,
        Email        VARCHAR(200) NOT NULL,
        RoleId       INT          NOT NULL,
        DepartmentId INT          NULL,
        IsActive     BIT          NOT NULL DEFAULT 1,
        CreatedAt    DATETIME     NOT NULL DEFAULT GETDATE(),

        CONSTRAINT FK_Users_Roles       FOREIGN KEY (RoleId)       REFERENCES Roles(RoleId),
        CONSTRAINT FK_Users_Departments FOREIGN KEY (DepartmentId) REFERENCES Departments(DepartmentId)
    );
END
GO

-- ----- Assets -----
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Assets')
BEGIN
    CREATE TABLE Assets (
        AssetId        INT IDENTITY(1,1) PRIMARY KEY,
        AssetTag       VARCHAR(50)    NOT NULL UNIQUE,
        AssetName      VARCHAR(200)   NOT NULL,
        Description    VARCHAR(1000)  NULL,
        CategoryId     INT            NOT NULL,
        DepartmentId   INT            NOT NULL,
        Status         VARCHAR(20)    NOT NULL DEFAULT 'Available'
                       CHECK (Status IN ('Available','CheckedOut','Maintenance','Retired')),
        Condition      VARCHAR(20)    NOT NULL DEFAULT 'Good'
                       CHECK (Condition IN ('New','Good','Fair','Poor','Damaged')),
        PurchasePrice  DECIMAL(12,2)  NULL,
        PurchaseDate   DATE           NULL,
        IsActive       BIT            NOT NULL DEFAULT 1,
        CreatedAt      DATETIME       NOT NULL DEFAULT GETDATE(),

        CONSTRAINT FK_Assets_Categories  FOREIGN KEY (CategoryId)  REFERENCES Categories(CategoryId),
        CONSTRAINT FK_Assets_Departments FOREIGN KEY (DepartmentId) REFERENCES Departments(DepartmentId)
    );
END
GO

-- ----- UserAssetPermissions (Item-Level Access) -----
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'UserAssetPermissions')
BEGIN
    CREATE TABLE UserAssetPermissions (
        PermissionId    INT IDENTITY(1,1) PRIMARY KEY,
        UserId          INT          NOT NULL,
        AssetId         INT          NOT NULL,
        PermissionLevel VARCHAR(20)  NOT NULL DEFAULT 'View'
                        CHECK (PermissionLevel IN ('View','Checkout','Manage')),
        GrantedAt       DATETIME     NOT NULL DEFAULT GETDATE(),
        GrantedBy       INT          NOT NULL,

        CONSTRAINT FK_UAP_Users   FOREIGN KEY (UserId)    REFERENCES Users(UserId),
        CONSTRAINT FK_UAP_Assets  FOREIGN KEY (AssetId)   REFERENCES Assets(AssetId),
        CONSTRAINT FK_UAP_Granter FOREIGN KEY (GrantedBy) REFERENCES Users(UserId),
        CONSTRAINT UQ_User_Asset  UNIQUE (UserId, AssetId)
    );
END
GO

-- ----- UserDepartmentPermissions (Department-Level Access) -----
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'UserDepartmentPermissions')
BEGIN
    CREATE TABLE UserDepartmentPermissions (
        PermissionId INT IDENTITY(1,1) PRIMARY KEY,
        UserId       INT      NOT NULL,
        DepartmentId INT      NOT NULL,
        GrantedAt    DATETIME NOT NULL DEFAULT GETDATE(),
        GrantedBy    INT      NOT NULL,

        CONSTRAINT FK_UDP_Users   FOREIGN KEY (UserId)       REFERENCES Users(UserId),
        CONSTRAINT FK_UDP_Depts   FOREIGN KEY (DepartmentId) REFERENCES Departments(DepartmentId),
        CONSTRAINT FK_UDP_Granter FOREIGN KEY (GrantedBy)    REFERENCES Users(UserId),
        CONSTRAINT UQ_User_Dept   UNIQUE (UserId, DepartmentId)
    );
END
GO

-- ----- CheckoutLogs -----
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'CheckoutLogs')
BEGIN
    CREATE TABLE CheckoutLogs (
        CheckoutId         INT IDENTITY(1,1) PRIMARY KEY,
        AssetId            INT          NOT NULL,
        UserId             INT          NOT NULL,
        CheckoutDate       DATETIME     NOT NULL DEFAULT GETDATE(),
        ExpectedReturnDate DATETIME     NULL,
        ActualReturnDate   DATETIME     NULL,
        Status             VARCHAR(20)  NOT NULL DEFAULT 'CheckedOut'
                           CHECK (Status IN ('CheckedOut','Returned','Overdue')),
        Notes              VARCHAR(500) NULL,

        CONSTRAINT FK_CL_Assets FOREIGN KEY (AssetId) REFERENCES Assets(AssetId),
        CONSTRAINT FK_CL_Users  FOREIGN KEY (UserId)  REFERENCES Users(UserId)
    );
END
GO


-- ============================================================
-- 2. INDEXES (Performance)
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Assets_Status')
    CREATE NONCLUSTERED INDEX IX_Assets_Status       ON Assets(Status);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Assets_DepartmentId')
    CREATE NONCLUSTERED INDEX IX_Assets_DepartmentId ON Assets(DepartmentId);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Assets_CategoryId')
    CREATE NONCLUSTERED INDEX IX_Assets_CategoryId   ON Assets(CategoryId);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_CheckoutLogs_Status')
    CREATE NONCLUSTERED INDEX IX_CheckoutLogs_Status ON CheckoutLogs(Status);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Users_RoleId')
    CREATE NONCLUSTERED INDEX IX_Users_RoleId        ON Users(RoleId);
GO


-- ============================================================
-- 3. STORED PROCEDURES
-- ============================================================

-- ----- SP: Authenticate User -----
IF OBJECT_ID('sp_AuthenticateUser', 'P') IS NOT NULL DROP PROCEDURE sp_AuthenticateUser;
GO
CREATE PROCEDURE sp_AuthenticateUser
    @Username     VARCHAR(100),
    @PasswordHash VARCHAR(256)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT u.UserId, u.Username, u.FullName, u.Email,
           r.RoleName, u.DepartmentId, d.DepartmentName,
           u.IsActive
    FROM   Users u
    INNER JOIN Roles r       ON u.RoleId = r.RoleId
    LEFT  JOIN Departments d ON u.DepartmentId = d.DepartmentId
    WHERE  u.Username     = @Username
      AND  u.PasswordHash = @PasswordHash
      AND  u.IsActive     = 1;
END
GO

-- ----- SP: Get Permitted Assets for an Employee -----
-- Returns assets the user can see via EITHER item-level OR department-level permissions
IF OBJECT_ID('sp_GetPermittedAssets', 'P') IS NOT NULL DROP PROCEDURE sp_GetPermittedAssets;
GO
CREATE PROCEDURE sp_GetPermittedAssets
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT DISTINCT
           a.AssetId, a.AssetTag, a.AssetName, a.Description,
           c.CategoryName, d.DepartmentName,
           a.Status, a.Condition, a.PurchasePrice, a.PurchaseDate,
           COALESCE(uap.PermissionLevel, CASE WHEN udp.PermissionId IS NOT NULL THEN 'Checkout' ELSE 'View' END) AS PermissionLevel
    FROM   Assets a
    INNER JOIN Categories  c ON a.CategoryId   = c.CategoryId
    INNER JOIN Departments d ON a.DepartmentId = d.DepartmentId
    LEFT  JOIN UserAssetPermissions      uap ON uap.AssetId = a.AssetId AND uap.UserId = @UserId
    LEFT  JOIN UserDepartmentPermissions udp ON udp.DepartmentId = a.DepartmentId AND udp.UserId = @UserId
    WHERE  a.IsActive = 1
      AND (uap.PermissionId IS NOT NULL OR udp.PermissionId IS NOT NULL)
    ORDER BY d.DepartmentName, a.AssetName;
END
GO

-- ----- SP: Get All Assets (Admin view) -----
IF OBJECT_ID('sp_GetAllAssets', 'P') IS NOT NULL DROP PROCEDURE sp_GetAllAssets;
GO
CREATE PROCEDURE sp_GetAllAssets
AS
BEGIN
    SET NOCOUNT ON;

    SELECT a.AssetId, a.AssetTag, a.AssetName, a.Description,
           c.CategoryName, c.CategoryId,
           d.DepartmentName, d.DepartmentId,
           a.Status, a.Condition, a.PurchasePrice, a.PurchaseDate,
           a.IsActive, a.CreatedAt
    FROM   Assets a
    INNER JOIN Categories  c ON a.CategoryId   = c.CategoryId
    INNER JOIN Departments d ON a.DepartmentId = d.DepartmentId
    ORDER BY a.CreatedAt DESC;
END
GO

-- ----- SP: Create Asset -----
IF OBJECT_ID('sp_CreateAsset', 'P') IS NOT NULL DROP PROCEDURE sp_CreateAsset;
GO
CREATE PROCEDURE sp_CreateAsset
    @AssetTag      VARCHAR(50),
    @AssetName     VARCHAR(200),
    @Description   VARCHAR(1000),
    @CategoryId    INT,
    @DepartmentId  INT,
    @Condition     VARCHAR(20),
    @PurchasePrice DECIMAL(12,2),
    @PurchaseDate  DATE
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO Assets (AssetTag, AssetName, Description, CategoryId, DepartmentId,
                        Condition, PurchasePrice, PurchaseDate)
    VALUES (@AssetTag, @AssetName, @Description, @CategoryId, @DepartmentId,
            @Condition, @PurchasePrice, @PurchaseDate);

    SELECT SCOPE_IDENTITY() AS NewAssetId;
END
GO

-- ----- SP: Delete Asset -----
IF OBJECT_ID('sp_DeleteAsset', 'P') IS NOT NULL DROP PROCEDURE sp_DeleteAsset;
GO
CREATE PROCEDURE sp_DeleteAsset
    @AssetId INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM Assets WHERE AssetId = @AssetId)
    BEGIN
        RAISERROR('Asset not found.', 16, 1);
        RETURN;
    END

    BEGIN TRANSACTION;

    DELETE FROM CheckoutLogs         WHERE AssetId = @AssetId;
    DELETE FROM UserAssetPermissions WHERE AssetId = @AssetId;
    DELETE FROM Assets               WHERE AssetId = @AssetId;

    COMMIT;
END
GO

-- ----- SP: Create Employee -----
IF OBJECT_ID('sp_CreateEmployee', 'P') IS NOT NULL DROP PROCEDURE sp_CreateEmployee;
GO
CREATE PROCEDURE sp_CreateEmployee
    @Username     VARCHAR(100),
    @PasswordHash VARCHAR(256),
    @FullName     VARCHAR(200),
    @Email        VARCHAR(200),
    @DepartmentId INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @EmployeeRoleId INT;
    SELECT @EmployeeRoleId = RoleId FROM Roles WHERE RoleName = 'Employee';

    INSERT INTO Users (Username, PasswordHash, FullName, Email, RoleId, DepartmentId)
    VALUES (@Username, @PasswordHash, @FullName, @Email, @EmployeeRoleId, @DepartmentId);

    SELECT SCOPE_IDENTITY() AS NewUserId;
END
GO

-- ----- SP: Delete Employee -----
IF OBJECT_ID('sp_DeleteEmployee', 'P') IS NOT NULL DROP PROCEDURE sp_DeleteEmployee;
GO
CREATE PROCEDURE sp_DeleteEmployee
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;

    -- Prevent deleting Admin accounts
    IF NOT EXISTS (
        SELECT 1 FROM Users u
        INNER JOIN Roles r ON u.RoleId = r.RoleId
        WHERE u.UserId = @UserId AND r.RoleName = 'Employee'
    )
    BEGIN
        RAISERROR('Employee account not found or cannot be deleted.', 16, 1);
        RETURN;
    END

    BEGIN TRANSACTION;

    -- Release any assets currently checked out by this employee
    UPDATE Assets
    SET    Status = 'Available'
    WHERE  AssetId IN (
        SELECT AssetId FROM CheckoutLogs
        WHERE  UserId = @UserId AND Status = 'CheckedOut'
    );

    DELETE FROM CheckoutLogs              WHERE UserId = @UserId;
    DELETE FROM UserAssetPermissions      WHERE UserId = @UserId OR GrantedBy = @UserId;
    DELETE FROM UserDepartmentPermissions WHERE UserId = @UserId OR GrantedBy = @UserId;
    DELETE FROM Users                     WHERE UserId = @UserId;

    COMMIT;
END
GO

-- ----- SP: Checkout Asset -----
IF OBJECT_ID('sp_CheckoutAsset', 'P') IS NOT NULL DROP PROCEDURE sp_CheckoutAsset;
GO
CREATE PROCEDURE sp_CheckoutAsset
    @AssetId            INT,
    @UserId             INT,
    @ExpectedReturnDate DATETIME,
    @Notes              VARCHAR(500)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;   -- any run-time error rolls back the whole transaction

    BEGIN TRANSACTION;

    -- Verify asset is available. UPDLOCK + HOLDLOCK keep the row locked until
    -- COMMIT, so two users cannot both pass this check for the same asset.
    IF NOT EXISTS (SELECT 1 FROM Assets WITH (UPDLOCK, HOLDLOCK)
                   WHERE AssetId = @AssetId AND Status = 'Available')
    BEGIN
        ROLLBACK TRANSACTION;
        RAISERROR('Asset is not available for checkout.', 16, 1);
        RETURN;
    END

    -- Verify user has checkout permission (item-level or department-level)
    IF NOT EXISTS (
        SELECT 1 FROM UserAssetPermissions
        WHERE UserId = @UserId AND AssetId = @AssetId AND PermissionLevel IN ('Checkout','Manage')
    )
    AND NOT EXISTS (
        SELECT 1 FROM UserDepartmentPermissions udp
        INNER JOIN Assets a ON a.DepartmentId = udp.DepartmentId
        WHERE udp.UserId = @UserId AND a.AssetId = @AssetId
    )
    BEGIN
        ROLLBACK TRANSACTION;
        RAISERROR('User does not have permission to checkout this asset.', 16, 1);
        RETURN;
    END

    -- Update asset status
    UPDATE Assets SET Status = 'CheckedOut' WHERE AssetId = @AssetId;

    -- Create checkout log
    INSERT INTO CheckoutLogs (AssetId, UserId, ExpectedReturnDate, Notes)
    VALUES (@AssetId, @UserId, @ExpectedReturnDate, @Notes);

    DECLARE @CheckoutId INT = SCOPE_IDENTITY();

    COMMIT TRANSACTION;

    SELECT @CheckoutId AS CheckoutId;
END
GO

-- ----- SP: Return Asset -----
IF OBJECT_ID('sp_ReturnAsset', 'P') IS NOT NULL DROP PROCEDURE sp_ReturnAsset;
GO
CREATE PROCEDURE sp_ReturnAsset
    @CheckoutId INT,
    @Notes      VARCHAR(500)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;   -- any run-time error rolls back the whole transaction

    DECLARE @AssetId INT;

    BEGIN TRANSACTION;

    SELECT @AssetId = AssetId
    FROM   CheckoutLogs WITH (UPDLOCK, HOLDLOCK)
    WHERE  CheckoutId = @CheckoutId AND Status = 'CheckedOut';

    IF @AssetId IS NULL
    BEGIN
        ROLLBACK TRANSACTION;
        RAISERROR('No active checkout found for this ID.', 16, 1);
        RETURN;
    END

    UPDATE CheckoutLogs
    SET    ActualReturnDate = GETDATE(),
           Status = 'Returned',
           Notes  = COALESCE(@Notes, Notes)
    WHERE  CheckoutId = @CheckoutId;

    UPDATE Assets SET Status = 'Available' WHERE AssetId = @AssetId;

    COMMIT TRANSACTION;
END
GO

-- ----- SP: Grant Asset Permission -----
IF OBJECT_ID('sp_GrantAssetPermission', 'P') IS NOT NULL DROP PROCEDURE sp_GrantAssetPermission;
GO
CREATE PROCEDURE sp_GrantAssetPermission
    @UserId          INT,
    @AssetId         INT,
    @PermissionLevel VARCHAR(20),
    @GrantedBy       INT
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM UserAssetPermissions WHERE UserId = @UserId AND AssetId = @AssetId)
    BEGIN
        UPDATE UserAssetPermissions
        SET    PermissionLevel = @PermissionLevel, GrantedAt = GETDATE(), GrantedBy = @GrantedBy
        WHERE  UserId = @UserId AND AssetId = @AssetId;
    END
    ELSE
    BEGIN
        INSERT INTO UserAssetPermissions (UserId, AssetId, PermissionLevel, GrantedBy)
        VALUES (@UserId, @AssetId, @PermissionLevel, @GrantedBy);
    END
END
GO

-- ----- SP: Grant Department Permission -----
IF OBJECT_ID('sp_GrantDepartmentPermission', 'P') IS NOT NULL DROP PROCEDURE sp_GrantDepartmentPermission;
GO
CREATE PROCEDURE sp_GrantDepartmentPermission
    @UserId       INT,
    @DepartmentId INT,
    @GrantedBy    INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM UserDepartmentPermissions WHERE UserId = @UserId AND DepartmentId = @DepartmentId)
    BEGIN
        INSERT INTO UserDepartmentPermissions (UserId, DepartmentId, GrantedBy)
        VALUES (@UserId, @DepartmentId, @GrantedBy);
    END
END
GO

-- ----- SP: Get Asset Status Summary (for REST API) -----
IF OBJECT_ID('sp_GetAssetStatusSummary', 'P') IS NOT NULL DROP PROCEDURE sp_GetAssetStatusSummary;
GO
CREATE PROCEDURE sp_GetAssetStatusSummary
AS
BEGIN
    SET NOCOUNT ON;

    SELECT Status, COUNT(*) AS Count
    FROM   Assets
    WHERE  IsActive = 1
    GROUP BY Status;
END
GO

-- ----- SP: Get Checkout History -----
IF OBJECT_ID('sp_GetCheckoutHistory', 'P') IS NOT NULL DROP PROCEDURE sp_GetCheckoutHistory;
GO
CREATE PROCEDURE sp_GetCheckoutHistory
    @AssetId INT = NULL,
    @UserId  INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT cl.CheckoutId, cl.AssetId, a.AssetTag, a.AssetName,
           cl.UserId, u.FullName AS EmployeeName,
           cl.CheckoutDate, cl.ExpectedReturnDate, cl.ActualReturnDate,
           cl.Status, cl.Notes
    FROM   CheckoutLogs cl
    INNER JOIN Assets a ON cl.AssetId = a.AssetId
    INNER JOIN Users  u ON cl.UserId  = u.UserId
    WHERE  (@AssetId IS NULL OR cl.AssetId = @AssetId)
      AND  (@UserId  IS NULL OR cl.UserId  = @UserId)
    ORDER BY cl.CheckoutDate DESC;
END
GO

-- ----- SP: Get All Employees (Admin) -----
IF OBJECT_ID('sp_GetAllEmployees', 'P') IS NOT NULL DROP PROCEDURE sp_GetAllEmployees;
GO
CREATE PROCEDURE sp_GetAllEmployees
AS
BEGIN
    SET NOCOUNT ON;

    SELECT u.UserId, u.Username, u.FullName, u.Email,
           d.DepartmentName, d.DepartmentId,
           u.IsActive, u.CreatedAt
    FROM   Users u
    INNER JOIN Roles       r ON u.RoleId       = r.RoleId
    LEFT  JOIN Departments d ON u.DepartmentId = d.DepartmentId
    WHERE  r.RoleName = 'Employee'
    ORDER BY u.FullName;
END
GO

-- ----- SP: Revoke Asset Permission -----
IF OBJECT_ID('sp_RevokeAssetPermission', 'P') IS NOT NULL DROP PROCEDURE sp_RevokeAssetPermission;
GO
CREATE PROCEDURE sp_RevokeAssetPermission
    @UserId  INT,
    @AssetId INT
AS
BEGIN
    SET NOCOUNT ON;
    DELETE FROM UserAssetPermissions WHERE UserId = @UserId AND AssetId = @AssetId;
END
GO

-- ----- SP: Revoke Department Permission -----
IF OBJECT_ID('sp_RevokeDepartmentPermission', 'P') IS NOT NULL DROP PROCEDURE sp_RevokeDepartmentPermission;
GO
CREATE PROCEDURE sp_RevokeDepartmentPermission
    @UserId       INT,
    @DepartmentId INT
AS
BEGIN
    SET NOCOUNT ON;
    DELETE FROM UserDepartmentPermissions WHERE UserId = @UserId AND DepartmentId = @DepartmentId;
END
GO

-- ----- SP: Update Asset -----
IF OBJECT_ID('sp_UpdateAsset', 'P') IS NOT NULL DROP PROCEDURE sp_UpdateAsset;
GO
CREATE PROCEDURE sp_UpdateAsset
    @AssetId       INT,
    @AssetName     VARCHAR(200),
    @Description   VARCHAR(1000),
    @CategoryId    INT,
    @DepartmentId  INT,
    @Status        VARCHAR(20),
    @Condition     VARCHAR(20),
    @PurchasePrice DECIMAL(12,2),
    @PurchaseDate  DATE,
    @IsActive      BIT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE Assets
    SET    AssetName     = @AssetName,
           Description   = @Description,
           CategoryId    = @CategoryId,
           DepartmentId  = @DepartmentId,
           Status        = @Status,
           Condition     = @Condition,
           PurchasePrice = @PurchasePrice,
           PurchaseDate  = @PurchaseDate,
           IsActive      = @IsActive
    WHERE  AssetId = @AssetId;
END
GO

-- ----- SP: Get Asset By Id -----
IF OBJECT_ID('sp_GetAssetById', 'P') IS NOT NULL DROP PROCEDURE sp_GetAssetById;
GO
CREATE PROCEDURE sp_GetAssetById
    @AssetId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT a.AssetId, a.AssetTag, a.AssetName, a.Description,
           c.CategoryName, c.CategoryId,
           d.DepartmentName, d.DepartmentId,
           a.Status, a.Condition, a.PurchasePrice, a.PurchaseDate,
           a.IsActive, a.CreatedAt
    FROM   Assets a
    INNER JOIN Categories  c ON a.CategoryId   = c.CategoryId
    INNER JOIN Departments d ON a.DepartmentId = d.DepartmentId
    WHERE  a.AssetId = @AssetId;
END
GO

-- ----- SP: Get User By Id -----
IF OBJECT_ID('sp_GetUserById', 'P') IS NOT NULL DROP PROCEDURE sp_GetUserById;
GO
CREATE PROCEDURE sp_GetUserById
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT u.UserId, u.Username, u.FullName, u.Email,
           r.RoleName, r.RoleId,
           d.DepartmentName, d.DepartmentId,
           u.IsActive, u.CreatedAt
    FROM   Users u
    INNER JOIN Roles       r ON u.RoleId       = r.RoleId
    LEFT  JOIN Departments d ON u.DepartmentId = d.DepartmentId
    WHERE  u.UserId = @UserId;
END
GO

-- ----- SP: Get Permissions For User -----
IF OBJECT_ID('sp_GetPermissionsForUser', 'P') IS NOT NULL DROP PROCEDURE sp_GetPermissionsForUser;
GO
CREATE PROCEDURE sp_GetPermissionsForUser
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;

    -- Item-level permissions
    SELECT 'Asset' AS PermissionType,
           uap.PermissionId, uap.AssetId, a.AssetTag, a.AssetName,
           NULL AS DepartmentId, NULL AS DepartmentName,
           uap.PermissionLevel, uap.GrantedAt
    FROM   UserAssetPermissions uap
    INNER JOIN Assets a ON uap.AssetId = a.AssetId
    WHERE  uap.UserId = @UserId

    UNION ALL

    -- Department-level permissions
    SELECT 'Department' AS PermissionType,
           udp.PermissionId, NULL AS AssetId, NULL AS AssetTag, NULL AS AssetName,
           udp.DepartmentId, d.DepartmentName,
           'View' AS PermissionLevel, udp.GrantedAt
    FROM   UserDepartmentPermissions udp
    INNER JOIN Departments d ON udp.DepartmentId = d.DepartmentId
    WHERE  udp.UserId = @UserId

    ORDER BY PermissionType, GrantedAt DESC;
END
GO


-- ============================================================
-- 4. SEED DATA
-- ============================================================

-- ----- Roles -----
IF NOT EXISTS (SELECT 1 FROM Roles)
BEGIN
    INSERT INTO Roles (RoleName) VALUES ('Admin'), ('Employee');
END
GO

-- ----- Departments -----
IF NOT EXISTS (SELECT 1 FROM Departments)
BEGIN
    INSERT INTO Departments (DepartmentName, DepartmentCode) VALUES
        ('Information Technology', 'IT'),
        ('Human Resources',       'HR'),
        ('Finance & Accounting',  'FIN'),
        ('Operations',            'OPS'),
        ('Research & Development','RND');
END
GO

-- ----- Categories -----
IF NOT EXISTS (SELECT 1 FROM Categories)
BEGIN
    INSERT INTO Categories (CategoryName, Description) VALUES
        ('Laptop',           'Portable computing devices'),
        ('Desktop',          'Stationary workstation computers'),
        ('Monitor',          'Display screens and monitors'),
        ('Projector',        'Presentation and display projectors'),
        ('Networking',       'Routers, switches, and network equipment'),
        ('Furniture',        'Office desks, chairs, and cabinets'),
        ('Lab Equipment',    'Specialized laboratory instruments'),
        ('Vehicle',          'Company vehicles and transport assets'),
        ('Software License', 'Licensed software subscriptions');
END
GO

-- ----- Users (passwords are SHA-256 of the plaintext shown in comments) -----
-- Admin:    admin / admin123    -> SHA-256: 240be518fabd2724ddb6f04eeb1da5967448d7e831c08c8fa822809f74c720a9
-- Employee: jsmith / pass123    -> SHA-256: 9b8769a4a742959a2d0298c36fb70623f2dfacda8436237df08d8dfd5b37374c
-- Employee: amiller / pass123
-- Employee: rjones / pass123
IF NOT EXISTS (SELECT 1 FROM Users)
BEGIN
    -- Admin user (no department)
    INSERT INTO Users (Username, PasswordHash, FullName, Email, RoleId, DepartmentId)
    VALUES ('admin',
            '240be518fabd2724ddb6f04eeb1da5967448d7e831c08c8fa822809f74c720a9',
            'System Administrator', 'admin@trackiefy.com',
            (SELECT RoleId FROM Roles WHERE RoleName = 'Admin'),
            NULL);

    -- Employees
    INSERT INTO Users (Username, PasswordHash, FullName, Email, RoleId, DepartmentId)
    VALUES ('jsmith',
            '9b8769a4a742959a2d0298c36fb70623f2dfacda8436237df08d8dfd5b37374c',
            'John Smith', 'john.smith@trackiefy.com',
            (SELECT RoleId FROM Roles WHERE RoleName = 'Employee'),
            (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'IT'));

    INSERT INTO Users (Username, PasswordHash, FullName, Email, RoleId, DepartmentId)
    VALUES ('amiller',
            '9b8769a4a742959a2d0298c36fb70623f2dfacda8436237df08d8dfd5b37374c',
            'Alice Miller', 'alice.miller@trackiefy.com',
            (SELECT RoleId FROM Roles WHERE RoleName = 'Employee'),
            (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'HR'));

    INSERT INTO Users (Username, PasswordHash, FullName, Email, RoleId, DepartmentId)
    VALUES ('rjones',
            '9b8769a4a742959a2d0298c36fb70623f2dfacda8436237df08d8dfd5b37374c',
            'Robert Jones', 'robert.jones@trackiefy.com',
            (SELECT RoleId FROM Roles WHERE RoleName = 'Employee'),
            (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'FIN'));
END
GO

-- ----- Assets (25 assets spread across departments) -----
IF NOT EXISTS (SELECT 1 FROM Assets)
BEGIN
    -- IT Department Assets
    INSERT INTO Assets (AssetTag, AssetName, Description, CategoryId, DepartmentId, Condition, PurchasePrice, PurchaseDate) VALUES
        ('IT-LAP-001', 'Dell Latitude 5540',       '14" Business Laptop, i7, 16GB RAM',           (SELECT CategoryId FROM Categories WHERE CategoryName = 'Laptop'),    (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'IT'), 'New',  1249.99, '2026-01-15'),
        ('IT-LAP-002', 'ThinkPad X1 Carbon',        '14" Ultrabook, i7, 32GB RAM',                 (SELECT CategoryId FROM Categories WHERE CategoryName = 'Laptop'),    (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'IT'), 'New',  1899.00, '2026-02-10'),
        ('IT-DSK-001', 'HP EliteDesk 800 G9',       'Desktop Tower, i5, 16GB RAM, 512GB SSD',      (SELECT CategoryId FROM Categories WHERE CategoryName = 'Desktop'),   (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'IT'), 'Good', 879.00,  '2025-06-20'),
        ('IT-MON-001', 'Dell UltraSharp U2723QE',   '27" 4K USB-C Hub Monitor',                    (SELECT CategoryId FROM Categories WHERE CategoryName = 'Monitor'),   (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'IT'), 'New',  619.99,  '2026-03-01'),
        ('IT-MON-002', 'LG 34WN80C-B',              '34" UltraWide USB-C Monitor',                 (SELECT CategoryId FROM Categories WHERE CategoryName = 'Monitor'),   (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'IT'), 'Good', 549.99,  '2025-11-15'),
        ('IT-NET-001', 'Cisco Catalyst 9200L',      '24-port Managed Network Switch',              (SELECT CategoryId FROM Categories WHERE CategoryName = 'Networking'),(SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'IT'), 'Good', 2350.00, '2025-03-10'),
        ('IT-SWL-001', 'Microsoft 365 E5',          'Enterprise license - 50 seats',               (SELECT CategoryId FROM Categories WHERE CategoryName = 'Software License'), (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'IT'), 'New', 2100.00, '2026-01-01');

    -- HR Department Assets
    INSERT INTO Assets (AssetTag, AssetName, Description, CategoryId, DepartmentId, Condition, PurchasePrice, PurchaseDate) VALUES
        ('HR-LAP-001', 'MacBook Air M3',            '15" Laptop for HR Director',                  (SELECT CategoryId FROM Categories WHERE CategoryName = 'Laptop'),    (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'HR'), 'New',  1299.00, '2026-04-01'),
        ('HR-FRN-001', 'Herman Miller Aeron Chair',  'Ergonomic office chair, Size B',              (SELECT CategoryId FROM Categories WHERE CategoryName = 'Furniture'), (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'HR'), 'New',  1395.00, '2026-02-20'),
        ('HR-FRN-002', 'Standing Desk - Uplift V2', '60x30 Electric Standing Desk, Walnut',        (SELECT CategoryId FROM Categories WHERE CategoryName = 'Furniture'), (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'HR'), 'Good', 599.00,  '2025-09-15'),
        ('HR-PRJ-001', 'Epson PowerLite 1795F',     'Full HD Wireless Projector',                  (SELECT CategoryId FROM Categories WHERE CategoryName = 'Projector'), (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'HR'), 'Good', 749.99,  '2025-07-01');

    -- Finance Department Assets
    INSERT INTO Assets (AssetTag, AssetName, Description, CategoryId, DepartmentId, Condition, PurchasePrice, PurchaseDate) VALUES
        ('FIN-LAP-001', 'Dell Latitude 7440',       '14" Business Laptop, i7, 16GB RAM',           (SELECT CategoryId FROM Categories WHERE CategoryName = 'Laptop'),    (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'FIN'), 'Good', 1449.00, '2025-10-10'),
        ('FIN-DSK-001', 'Lenovo ThinkCentre M90q',  'Tiny Desktop, i5, 8GB RAM',                   (SELECT CategoryId FROM Categories WHERE CategoryName = 'Desktop'),   (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'FIN'), 'Good', 729.00,  '2025-08-01'),
        ('FIN-MON-001', 'Dell P2422H',              '24" FHD IPS Monitor',                         (SELECT CategoryId FROM Categories WHERE CategoryName = 'Monitor'),   (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'FIN'), 'Good', 229.99,  '2025-08-01'),
        ('FIN-MON-002', 'Dell P2422H',              '24" FHD IPS Monitor (second unit)',            (SELECT CategoryId FROM Categories WHERE CategoryName = 'Monitor'),   (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'FIN'), 'Fair', 229.99,  '2024-12-15'),
        ('FIN-SWL-001', 'QuickBooks Enterprise',    'Accounting suite - 10 user license',          (SELECT CategoryId FROM Categories WHERE CategoryName = 'Software License'), (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'FIN'), 'New', 1740.00, '2026-01-01');

    -- Operations Department Assets
    INSERT INTO Assets (AssetTag, AssetName, Description, CategoryId, DepartmentId, Condition, PurchasePrice, PurchaseDate) VALUES
        ('OPS-VEH-001', 'Ford Transit Connect',     '2025 Cargo Van, White',                       (SELECT CategoryId FROM Categories WHERE CategoryName = 'Vehicle'),   (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'OPS'), 'Good', 32500.00,'2025-04-20'),
        ('OPS-VEH-002', 'Toyota Tacoma SR5',         '2026 Pickup Truck, Silver',                   (SELECT CategoryId FROM Categories WHERE CategoryName = 'Vehicle'),   (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'OPS'), 'New',  38750.00,'2026-01-10'),
        ('OPS-FRN-001', 'Steel Storage Cabinet',    '72" Industrial Storage, Grey',                (SELECT CategoryId FROM Categories WHERE CategoryName = 'Furniture'), (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'OPS'), 'Good', 489.00,  '2025-02-01'),
        ('OPS-LAP-001', 'Panasonic Toughbook 40',   'Rugged Field Laptop, MIL-STD',               (SELECT CategoryId FROM Categories WHERE CategoryName = 'Laptop'),    (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'OPS'), 'New',  3499.00, '2026-03-15');

    -- R&D Department Assets
    INSERT INTO Assets (AssetTag, AssetName, Description, CategoryId, DepartmentId, Condition, PurchasePrice, PurchaseDate) VALUES
        ('RND-LAB-001', 'Keysight DSOX3024G',       '4-Channel 200MHz Digital Oscilloscope',       (SELECT CategoryId FROM Categories WHERE CategoryName = 'Lab Equipment'), (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'RND'), 'New',  5420.00, '2026-05-01'),
        ('RND-LAB-002', 'Fluke 87V Industrial DMM', 'True RMS Digital Multimeter',                 (SELECT CategoryId FROM Categories WHERE CategoryName = 'Lab Equipment'), (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'RND'), 'Good', 439.99,  '2025-11-01'),
        ('RND-LAP-001', 'Dell Precision 5680',       '16" Mobile Workstation, i9, 64GB, RTX 3500', (SELECT CategoryId FROM Categories WHERE CategoryName = 'Laptop'),        (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'RND'), 'New',  3299.00, '2026-04-15'),
        ('RND-DSK-001', 'HP Z4 G5 Workstation',     'Tower Workstation, Xeon W5-2445, 128GB ECC',  (SELECT CategoryId FROM Categories WHERE CategoryName = 'Desktop'),       (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'RND'), 'New',  4899.00, '2026-02-28'),
        ('RND-SWL-001', 'MATLAB R2026a',            'Academic license - 5 seats',                  (SELECT CategoryId FROM Categories WHERE CategoryName = 'Software License'), (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'RND'), 'New', 6350.00, '2026-01-01');
END
GO

-- ----- Permissions: Seed demo permissions -----
-- John Smith (IT dept employee) gets:
--   • Department-level access to IT (sees all IT assets)
--   • Item-level checkout permission on HR-LAP-001
IF NOT EXISTS (SELECT 1 FROM UserDepartmentPermissions)
BEGIN
    DECLARE @AdminId  INT = (SELECT UserId FROM Users WHERE Username = 'admin');
    DECLARE @JSmithId INT = (SELECT UserId FROM Users WHERE Username = 'jsmith');
    DECLARE @AMillerId INT = (SELECT UserId FROM Users WHERE Username = 'amiller');
    DECLARE @RJonesId INT = (SELECT UserId FROM Users WHERE Username = 'rjones');

    -- John Smith: full IT department access + specific HR laptop
    INSERT INTO UserDepartmentPermissions (UserId, DepartmentId, GrantedBy)
    VALUES (@JSmithId, (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'IT'), @AdminId);

    INSERT INTO UserAssetPermissions (UserId, AssetId, PermissionLevel, GrantedBy)
    VALUES (@JSmithId, (SELECT AssetId FROM Assets WHERE AssetTag = 'HR-LAP-001'), 'Checkout', @AdminId);

    -- Alice Miller: full HR department access + specific Finance monitor
    INSERT INTO UserDepartmentPermissions (UserId, DepartmentId, GrantedBy)
    VALUES (@AMillerId, (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'HR'), @AdminId);

    INSERT INTO UserAssetPermissions (UserId, AssetId, PermissionLevel, GrantedBy)
    VALUES (@AMillerId, (SELECT AssetId FROM Assets WHERE AssetTag = 'FIN-MON-001'), 'View', @AdminId);

    -- Robert Jones: full Finance department access
    INSERT INTO UserDepartmentPermissions (UserId, DepartmentId, GrantedBy)
    VALUES (@RJonesId, (SELECT DepartmentId FROM Departments WHERE DepartmentCode = 'FIN'), @AdminId);
END
GO

-- ----- Checkout Logs: Seed one active checkout -----
IF NOT EXISTS (SELECT 1 FROM CheckoutLogs)
BEGIN
    DECLARE @JSmith INT = (SELECT UserId FROM Users WHERE Username = 'jsmith');
    DECLARE @LaptopId INT = (SELECT AssetId FROM Assets WHERE AssetTag = 'IT-LAP-001');

    -- John Smith checked out IT-LAP-001
    UPDATE Assets SET Status = 'CheckedOut' WHERE AssetId = @LaptopId;

    INSERT INTO CheckoutLogs (AssetId, UserId, ExpectedReturnDate, Notes)
    VALUES (@LaptopId, @JSmith, DATEADD(DAY, 14, GETDATE()), 'Assigned for remote work sprint');
END
GO


-- ============================================================
-- 5. VERIFICATION QUERIES (run manually to confirm seed data)
-- ============================================================
/*
SELECT * FROM Roles;
SELECT * FROM Departments;
SELECT * FROM Categories;
SELECT UserId, Username, FullName, Email, RoleId, DepartmentId, IsActive FROM Users;
SELECT AssetId, AssetTag, AssetName, Status, Condition FROM Assets;
SELECT * FROM UserAssetPermissions;
SELECT * FROM UserDepartmentPermissions;
SELECT * FROM CheckoutLogs;

-- Test: What can John Smith see?
EXEC sp_GetPermittedAssets @UserId = 2;

-- Test: Asset status summary
EXEC sp_GetAssetStatusSummary;
*/
