dotnet restore src\OpenDictionary.csproj
dotnet publish src\OpenDictionary.csproj -c Release
rmdir /S /Q Release
xcopy /S src\bin\Release\net9.0\ Release\