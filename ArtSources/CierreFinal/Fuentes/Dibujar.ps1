$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -TypeDefinition ([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Faroles.cs'))) -ReferencedAssemblies 'System.Drawing'
[Faroles]::Render((Join-Path $PSScriptRoot 'Capas'))