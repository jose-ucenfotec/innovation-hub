-- 00-borrar.sql · Borra la base InnovationHub para empezar de cero.
USE master;
GO

IF DB_ID('InnovationHub') IS NOT NULL
BEGIN
    ALTER DATABASE InnovationHub SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE InnovationHub;
END
GO