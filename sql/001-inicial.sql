IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202124655_Inicial'
)
BEGIN
    CREATE TABLE [Areas] (
        [Id] int NOT NULL IDENTITY,
        [Nombre] nvarchar(100) NOT NULL,
        [Activa] bit NOT NULL,
        CONSTRAINT [PK_Areas] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202124655_Inicial'
)
BEGIN
    CREATE TABLE [Usuarios] (
        [Id] int NOT NULL IDENTITY,
        [Login] nvarchar(64) NOT NULL,
        [Nombre] nvarchar(200) NOT NULL,
        [Email] nvarchar(200) NULL,
        [Rol] nvarchar(20) NOT NULL,
        [AreaId] int NULL,
        [Activo] bit NOT NULL,
        CONSTRAINT [PK_Usuarios] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Usuarios_Areas_AreaId] FOREIGN KEY ([AreaId]) REFERENCES [Areas] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202124655_Inicial'
)
BEGIN
    CREATE TABLE [Tickets] (
        [Id] int NOT NULL IDENTITY,
        [Titulo] nvarchar(200) NOT NULL,
        [Descripcion] nvarchar(4000) NOT NULL,
        [Estado] nvarchar(20) NOT NULL,
        [CreadorId] int NOT NULL,
        [AreaId] int NULL,
        [EjecutorId] int NULL,
        [CreadoEn] datetimeoffset NOT NULL,
        [VenceEn] datetimeoffset NOT NULL,
        [VencidoEn] datetimeoffset NULL,
        [CerradoEn] datetimeoffset NULL,
        [Resolucion] nvarchar(2000) NULL,
        [Reaperturas] int NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Tickets] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Tickets_Areas_AreaId] FOREIGN KEY ([AreaId]) REFERENCES [Areas] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Tickets_Usuarios_CreadorId] FOREIGN KEY ([CreadorId]) REFERENCES [Usuarios] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Tickets_Usuarios_EjecutorId] FOREIGN KEY ([EjecutorId]) REFERENCES [Usuarios] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202124655_Inicial'
)
BEGIN
    CREATE TABLE [TicketEvidencias] (
        [Id] int NOT NULL IDENTITY,
        [TicketId] int NOT NULL,
        [NombreOriginal] nvarchar(255) NOT NULL,
        [ClaveAlmacen] nvarchar(200) NOT NULL,
        [ContentType] nvarchar(150) NOT NULL,
        [TamanoBytes] bigint NOT NULL,
        [Sha256] char(64) NOT NULL,
        [SubidaPorId] int NOT NULL,
        [SubidaEn] datetimeoffset NOT NULL,
        CONSTRAINT [PK_TicketEvidencias] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TicketEvidencias_Tickets_TicketId] FOREIGN KEY ([TicketId]) REFERENCES [Tickets] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_TicketEvidencias_Usuarios_SubidaPorId] FOREIGN KEY ([SubidaPorId]) REFERENCES [Usuarios] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202124655_Inicial'
)
BEGIN
    CREATE TABLE [TicketMovimientos] (
        [Id] bigint NOT NULL IDENTITY,
        [TicketId] int NOT NULL,
        [Tipo] nvarchar(30) NOT NULL,
        [EstadoAnterior] nvarchar(20) NULL,
        [EstadoNuevo] nvarchar(20) NOT NULL,
        [UsuarioId] int NULL,
        [AreaId] int NULL,
        [Fecha] datetimeoffset NOT NULL,
        [Comentario] nvarchar(2000) NULL,
        CONSTRAINT [PK_TicketMovimientos] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TicketMovimientos_Areas_AreaId] FOREIGN KEY ([AreaId]) REFERENCES [Areas] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TicketMovimientos_Tickets_TicketId] FOREIGN KEY ([TicketId]) REFERENCES [Tickets] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_TicketMovimientos_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Usuarios] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202124655_Inicial'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Activa', N'Nombre') AND [object_id] = OBJECT_ID(N'[Areas]'))
        SET IDENTITY_INSERT [Areas] ON;
    EXEC(N'INSERT INTO [Areas] ([Id], [Activa], [Nombre])
    VALUES (1, CAST(1 AS bit), N''Sistemas''),
    (2, CAST(1 AS bit), N''Mantenimiento''),
    (3, CAST(1 AS bit), N''Recursos Humanos'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Activa', N'Nombre') AND [object_id] = OBJECT_ID(N'[Areas]'))
        SET IDENTITY_INSERT [Areas] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202124655_Inicial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Areas_Nombre] ON [Areas] ([Nombre]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202124655_Inicial'
)
BEGIN
    CREATE INDEX [IX_TicketEvidencias_SubidaPorId] ON [TicketEvidencias] ([SubidaPorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202124655_Inicial'
)
BEGIN
    CREATE INDEX [IX_TicketEvidencias_TicketId] ON [TicketEvidencias] ([TicketId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202124655_Inicial'
)
BEGIN
    CREATE INDEX [IX_TicketMovimientos_AreaId] ON [TicketMovimientos] ([AreaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202124655_Inicial'
)
BEGIN
    CREATE INDEX [IX_TicketMovimientos_TicketId_Fecha] ON [TicketMovimientos] ([TicketId], [Fecha]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202124655_Inicial'
)
BEGIN
    CREATE INDEX [IX_TicketMovimientos_UsuarioId] ON [TicketMovimientos] ([UsuarioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202124655_Inicial'
)
BEGIN
    CREATE INDEX [IX_Tickets_AreaId_Estado] ON [Tickets] ([AreaId], [Estado]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202124655_Inicial'
)
BEGIN
    CREATE INDEX [IX_Tickets_CreadorId] ON [Tickets] ([CreadorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202124655_Inicial'
)
BEGIN
    CREATE INDEX [IX_Tickets_EjecutorId] ON [Tickets] ([EjecutorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202124655_Inicial'
)
BEGIN
    CREATE INDEX [IX_Tickets_Estado] ON [Tickets] ([Estado]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202124655_Inicial'
)
BEGIN
    CREATE INDEX [IX_Tickets_VenceEn] ON [Tickets] ([VenceEn]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202124655_Inicial'
)
BEGIN
    CREATE INDEX [IX_Usuarios_AreaId] ON [Usuarios] ([AreaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202124655_Inicial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Usuarios_Login] ON [Usuarios] ([Login]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202124655_Inicial'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202124655_Inicial', N'9.0.23');
END;

COMMIT;
GO

