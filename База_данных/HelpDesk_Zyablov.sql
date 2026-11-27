CREATE DATABASE HelpDesk_Zyablov;
GO

USE HelpDesk_Zyablov;
GO

-- =============================================
-- Создание таблиц
-- =============================================

CREATE TABLE Roles
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(50) NOT NULL UNIQUE
);
GO

CREATE TABLE Categories
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL UNIQUE
);
GO

CREATE TABLE Priorities
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(50) NOT NULL UNIQUE,
    SortOrder INT NOT NULL
);
GO

CREATE TABLE Statuses
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(50) NOT NULL UNIQUE
);
GO

CREATE TABLE Users
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Login NVARCHAR(50) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(255) NOT NULL,
    FullName NVARCHAR(150) NOT NULL,
    RoleId INT NOT NULL,
    IsActive BIT NOT NULL DEFAULT 1,
    CONSTRAINT FK_Users_Roles
        FOREIGN KEY (RoleId) REFERENCES Roles(Id)
);
GO

CREATE TABLE Tickets
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    UserId INT NOT NULL,
    CategoryId INT NOT NULL,
    Description NVARCHAR(1000) NOT NULL,
    PriorityId INT NOT NULL,
    StatusId INT NOT NULL,
    AssignedUserId INT NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    UpdatedAt DATETIME2 NULL,

    CONSTRAINT FK_Tickets_Users
        FOREIGN KEY (UserId) REFERENCES Users(Id),
    CONSTRAINT FK_Tickets_Categories
        FOREIGN KEY (CategoryId) REFERENCES Categories(Id),
    CONSTRAINT FK_Tickets_Priorities
        FOREIGN KEY (PriorityId) REFERENCES Priorities(Id),
    CONSTRAINT FK_Tickets_Statuses
        FOREIGN KEY (StatusId) REFERENCES Statuses(Id),
    CONSTRAINT FK_Tickets_AssignedUser
        FOREIGN KEY (AssignedUserId) REFERENCES Users(Id)
);
GO

-- =============================================
-- Заполнение справочников и тестовых данных
-- =============================================

SET IDENTITY_INSERT Roles ON;
INSERT INTO Roles (Id, Name)
VALUES
    (1, N'Пользователь'),
    (2, N'Специалист'),
    (3, N'Администратор');
SET IDENTITY_INSERT Roles OFF;
GO

SET IDENTITY_INSERT Categories ON;
INSERT INTO Categories (Id, Name)
VALUES
    (1, N'Оборудование'),
    (2, N'Программное обеспечение'),
    (3, N'Сеть'),
    (4, N'Учётная запись'),
    (5, N'Периферия'),
    (6, N'Другое');
SET IDENTITY_INSERT Categories OFF;
GO

SET IDENTITY_INSERT Priorities ON;
INSERT INTO Priorities (Id, Name, SortOrder)
VALUES
    (1, N'Низкий', 1),
    (2, N'Средний', 2),
    (3, N'Высокий', 3);
SET IDENTITY_INSERT Priorities OFF;
GO

SET IDENTITY_INSERT Statuses ON;
INSERT INTO Statuses (Id, Name)
VALUES
    (1, N'Новая'),
    (2, N'В работе'),
    (3, N'Выполнена'),
    (4, N'Отклонена');
SET IDENTITY_INSERT Statuses OFF;
GO

SET IDENTITY_INSERT Users ON;
INSERT INTO Users (Id, Login, PasswordHash, FullName, RoleId, IsActive)
VALUES
    (1, N'admin', N'TEMP_ADMIN', N'Администратор системы', 3, 1),
    (2, N'support1', N'TEMP_SUPPORT', N'Специалист технической поддержки', 2, 1),
    (3, N'user1', N'TEMP_USER', N'Тестовый пользователь', 1, 1);
SET IDENTITY_INSERT Users OFF;
GO

SET IDENTITY_INSERT Tickets ON;
INSERT INTO Tickets (Id, UserId, CategoryId, Description, PriorityId, StatusId, AssignedUserId, CreatedAt, UpdatedAt)
VALUES
    (1, 3, 3, N'Нет доступа в интернет', 3, 1, NULL, '2026-11-27T21:05:52.6099030', NULL),
    (2, 3, 2, N'Не запускается Microsoft Word', 2, 2, 2, '2026-11-27T21:05:52.6099030', NULL),
    (3, 3, 1, N'Не включается компьютер', 3, 2, 2, '2026-11-27T21:05:52.6099030', NULL),
    (4, 3, 5, N'Не работает принтер', 2, 1, NULL, '2026-11-27T21:05:52.6099030', NULL),
    (5, 3, 4, N'Не удаётся войти в учётную запись', 3, 4, 2, '2026-11-27T21:05:52.6099030', NULL);
SET IDENTITY_INSERT Tickets OFF;
GO
