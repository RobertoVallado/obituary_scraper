-- Run this script as a SQL Server administrator
-- Creates the ObituaryScraper database

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'ObituaryScraper')
BEGIN
    CREATE DATABASE ObituaryScraper;
    PRINT 'Database ObituaryScraper created.';
END
ELSE
BEGIN
    PRINT 'Database ObituaryScraper already exists.';
END
GO
