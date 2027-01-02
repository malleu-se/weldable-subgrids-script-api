#!/bin/sh
# Everything off line: a plain C# 6 compile of the mod, the game's own mod compiler and whitelist, the unit tests.
# Needs the .NET SDK, Windows, and SEBin set to Space Engineers' Bin64 folder.
cd "$(dirname "$0")"; : "${SEBin:?set SEBin to the Bin64 folder of Space Engineers}"; export SEBin
dotnet build compile/WSAPI.Compile.csproj -v q --no-incremental || exit 1
dotnet build gamecheck/WSAPI.GameCheck.csproj -v q || exit 1
dotnet build unit/WSAPI.Tests.csproj -v q || exit 1
G=gamecheck/bin/Debug/net48/WSAPI.GameCheck.exe
$G "$SEBin" mod ../mod/WSAPI_mod/Data/Scripts/WSAPI && $G "$SEBin" script ../samples/2_proposed_api.cs && $G "$SEBin" script unit/PerType.cs.txt || exit 1
unit/bin/Debug/net48/WSAPI.Tests.exe "$SEBin"
