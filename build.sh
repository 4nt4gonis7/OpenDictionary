#!/bin/bash

dotnet restore src/OpenDictionary.csproj
dotnet publish src/OpenDictionary.csproj -c Release 
rm -rfd Release
cp -r src/bin/Release/net9.0/publish Release

