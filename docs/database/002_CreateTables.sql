USE ObituaryScraper;
GO

-- Obituaries table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Obituaries')
BEGIN
    CREATE TABLE Obituaries (
        Id          UNIQUEIDENTIFIER    NOT NULL DEFAULT NEWID(),
        Name        NVARCHAR(500)       NOT NULL,
        Summary     NVARCHAR(2000)      NOT NULL DEFAULT '',
        Url         NVARCHAR(1000)      NOT NULL,
        PostedDate  DATETIME2           NOT NULL,
        CreatedAt   DATETIME2           NOT NULL DEFAULT GETUTCDATE(),

        CONSTRAINT PK_Obituaries PRIMARY KEY (Id),
        CONSTRAINT UQ_Obituaries_Url UNIQUE (Url)
    );

    PRINT 'Table Obituaries created.';
END
ELSE
BEGIN
    PRINT 'Table Obituaries already exists.';
END
GO

-- Index on PostedDate for sorted queries
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Obituaries_PostedDate' AND object_id = OBJECT_ID('Obituaries'))
BEGIN
    CREATE INDEX IX_Obituaries_PostedDate ON Obituaries (PostedDate DESC);
    PRINT 'Index IX_Obituaries_PostedDate created.';
END
GO
