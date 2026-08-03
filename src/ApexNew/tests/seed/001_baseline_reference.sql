-- D-18: baseline reference/lookup seed for integration tests.
-- Applied once against a fresh Testcontainer at fixture initialization. Reference tables
-- listed in TablesToIgnore in SqlServerFixture survive Respawn resets between tests; every
-- other table is truncated so tests remain independent.
IF SCHEMA_ID('apex') IS NULL EXEC('CREATE SCHEMA apex');

IF OBJECT_ID('apex.RefLookup') IS NULL
    CREATE TABLE apex.RefLookup (
        Code        NVARCHAR(32)  NOT NULL PRIMARY KEY,
        DisplayName NVARCHAR(128) NOT NULL
    );

IF OBJECT_ID('apex.HealthProbe') IS NULL
    CREATE TABLE apex.HealthProbe (
        Id         INT IDENTITY(1,1) PRIMARY KEY,
        CreatedUtc DATETIMEOFFSET   NOT NULL
    );

MERGE apex.RefLookup AS t
USING (VALUES ('ACTIVE','Active'), ('INACTIVE','Inactive')) AS s(Code, DisplayName)
    ON t.Code = s.Code
WHEN NOT MATCHED THEN INSERT (Code, DisplayName) VALUES (s.Code, s.DisplayName);
