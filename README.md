## Commands to Run the Project

### 1. Open the Project Folder

```powershell
cd E:\Hexaware\MatchArena
```

### 2. Check .NET SDK Version

```powershell
dotnet --version
```

### 3. Restore Dependencies

```powershell
dotnet restore
```

### 4. Build the Project

```powershell
dotnet build
```

### 5. Run the C# Application

```powershell
dotnet run
```

### 6. Run Unit Tests

Run all tests from the solution folder:

```powershell
dotnet test
```

### 7. Check SQL Server Connectivity

Check whether SQL Server is accessible and the database exists:

```powershell
sqlcmd -S "LAPTOP-DEE60QEQ\MSSQLSERVER01" -E -C -d MatchArenaDB -Q "SELECT @@SERVERNAME AS ServerName, DB_NAME() AS DatabaseName;"
```

### 8. Test C# Database Connection

If the `SqlConnectionTest` project is available:

```powershell
dotnet run --project SqlConnectionTest
```

### 9. Check Database Tables

```powershell
sqlcmd -S "LAPTOP-DEE60QEQ\MSSQLSERVER01" -E -C -d MatchArenaDB -Q "SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE';"
```

### Command Summary

| Purpose | Command |
|---|---|
| Restore packages | `dotnet restore` |
| Build application | `dotnet build` |
| Run application | `dotnet run` |
| Run tests | `dotnet test` |
| Check SQL connection | `sqlcmd ...` |
| Test C# connection | `dotnet run --project SqlConnectionTest` |