USE ObituaryScraper;
GO

-- ObituaryNames table: normalized first/last name split from Obituaries.Name
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ObituaryNames')
BEGIN
    CREATE TABLE ObituaryNames (
        Id          UNIQUEIDENTIFIER    NOT NULL DEFAULT NEWID(),
        ObituaryId  UNIQUEIDENTIFIER    NOT NULL,
        FirstName   NVARCHAR(250)       NOT NULL,
        LastName    NVARCHAR(250)       NOT NULL,

        CONSTRAINT PK_ObituaryNames PRIMARY KEY (Id),
        CONSTRAINT FK_ObituaryNames_Obituaries
            FOREIGN KEY (ObituaryId) REFERENCES Obituaries(Id) ON DELETE CASCADE,
        CONSTRAINT UQ_ObituaryNames_ObituaryId UNIQUE (ObituaryId)
    );

    CREATE INDEX IX_ObituaryNames_LastName  ON ObituaryNames (LastName);
    CREATE INDEX IX_ObituaryNames_FirstName ON ObituaryNames (FirstName);

    PRINT 'Table ObituaryNames created.';
END
ELSE
BEGIN
    PRINT 'Table ObituaryNames already exists.';
END
GO

-- Populate ObituaryNames from existing Obituaries rows not yet present.
-- FirstName = everything before the first space.
-- LastName  = everything after the last space.
-- Names with no space are stored in LastName with an empty FirstName.
INSERT INTO ObituaryNames (Id, ObituaryId, FirstName, LastName)
SELECT
    NEWID(),
    o.Id,
    -- FirstName: text before the first space (empty string if no space)
    CASE
        WHEN CHARINDEX(' ', LTRIM(RTRIM(o.Name))) > 0
        THEN LEFT(LTRIM(RTRIM(o.Name)), CHARINDEX(' ', LTRIM(RTRIM(o.Name))) - 1)
        ELSE ''
    END,
    -- LastName: text after the last space (full name if no space)
    CASE
        WHEN CHARINDEX(' ', LTRIM(RTRIM(o.Name))) > 0
        THEN RIGHT(LTRIM(RTRIM(o.Name)), CHARINDEX(' ', REVERSE(LTRIM(RTRIM(o.Name)))) - 1)
        ELSE LTRIM(RTRIM(o.Name))
    END
FROM Obituaries o
WHERE NOT EXISTS (
    SELECT 1 FROM ObituaryNames n WHERE n.ObituaryId = o.Id
);

PRINT CONCAT(@@ROWCOUNT, ' row(s) inserted into ObituaryNames.');
GO
