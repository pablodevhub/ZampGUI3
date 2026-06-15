@echo off
del /s /q .\publish
dotnet publish --self-contained -r win-x64 -o .\publish
