$ErrorActionPreference = "Stop"

"Checking tracked-source candidates..."

$badPatterns = @(
    "C:\\Users\\",
    "YzK12",
    "E:\\ARCGIS",
    "Desktop\\data"
)

$files = Get-ChildItem -LiteralPath $PSScriptRoot -Recurse -File |
    Where-Object {
        $_.FullName -notmatch "\\(bin|obj|__pycache__|\.git)\\" -and
        $_.Name -ne "check_repo.ps1"
    }

foreach ($pattern in $badPatterns) {
    $matches = $files | Select-String -Pattern ([regex]::Escape($pattern)) -ErrorAction SilentlyContinue
    if ($matches) {
        "Pattern found: $pattern"
        $matches | Select-Object Path, LineNumber, Line | Format-Table -AutoSize
        exit 1
    }
}

python -m py_compile (Join-Path $PSScriptRoot "mcp_workflows\inspect_current_state.py")

"OK"
