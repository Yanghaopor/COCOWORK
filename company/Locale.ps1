# Standalone scripts share the display-language resolver with the terminal.
if(!('Coco.L' -as [type])){
    $officeSource=Join-Path (Split-Path -Parent $PSScriptRoot) 'office'
    Add-Type -LiteralPath @((Join-Path $officeSource 'Language.cs'),(Join-Path $officeSource 'English.cs'))
}
