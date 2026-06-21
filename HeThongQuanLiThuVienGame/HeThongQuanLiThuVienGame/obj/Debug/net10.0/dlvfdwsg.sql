CREATE TABLE [Games] (
    [Id] int NOT NULL IDENTITY,
    [Title] nvarchar(max) NOT NULL,
    [Genre] nvarchar(max) NOT NULL,
    [Price] decimal(18,2) NOT NULL,
    [Publisher] nvarchar(max) NULL,
    [ImageUrl] nvarchar(max) NULL,
    [Description] nvarchar(max) NULL,
    [IsFeatured] bit NOT NULL,
    [MinSystemRequirements] nvarchar(max) NULL,
    [RecSystemRequirements] nvarchar(max) NULL,
    CONSTRAINT [PK_Games] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [Users] (
    [Id] int NOT NULL IDENTITY,
    [Username] nvarchar(max) NOT NULL,
    [Password] nvarchar(max) NOT NULL,
    [Nickname] nvarchar(max) NOT NULL,
    [Role] nvarchar(max) NOT NULL,
    [WalletBalance] decimal(18,2) NOT NULL,
    [DateOfBirth] datetime2 NULL,
    CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [BoughtGames] (
    [Id] int NOT NULL IDENTITY,
    [UserId] int NOT NULL,
    [GameId] int NOT NULL,
    [PurchaseDate] datetime2 NOT NULL,
    CONSTRAINT [PK_BoughtGames] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_BoughtGames_Games_GameId] FOREIGN KEY ([GameId]) REFERENCES [Games] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_BoughtGames_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [TopUpRequests] (
    [Id] int NOT NULL IDENTITY,
    [UserId] int NOT NULL,
    [Amount] decimal(18,2) NOT NULL,
    [Status] nvarchar(max) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_TopUpRequests] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_TopUpRequests_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
);
GO


IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'DateOfBirth', N'Nickname', N'Password', N'Role', N'Username', N'WalletBalance') AND [object_id] = OBJECT_ID(N'[Users]'))
    SET IDENTITY_INSERT [Users] ON;
INSERT INTO [Users] ([Id], [DateOfBirth], [Nickname], [Password], [Role], [Username], [WalletBalance])
VALUES (1, '2000-01-01T00:00:00.0000000', N'Quản Trị Viên', N'123', N'Admin', N'admin', 0.0),
(2, '2005-05-15T00:00:00.0000000', N'con trai chủ tịch', N'123', N'User', N'user1', 50000.0);
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'DateOfBirth', N'Nickname', N'Password', N'Role', N'Username', N'WalletBalance') AND [object_id] = OBJECT_ID(N'[Users]'))
    SET IDENTITY_INSERT [Users] OFF;
GO


CREATE INDEX [IX_BoughtGames_GameId] ON [BoughtGames] ([GameId]);
GO


CREATE INDEX [IX_BoughtGames_UserId] ON [BoughtGames] ([UserId]);
GO


CREATE INDEX [IX_TopUpRequests_UserId] ON [TopUpRequests] ([UserId]);
GO


