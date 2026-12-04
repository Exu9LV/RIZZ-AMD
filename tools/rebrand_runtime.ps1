# Rebrands the embedded engine strings in RIZZ_AMD.exe from "RAZDA4A XEN" to "RIZZ AMD".
# Replacements are byte-length preserving (padded with spaces), so every pointer,
# length table and packed string table in the binary stays valid.
#
# Usage:  pwsh -NoProfile -File tools\rebrand_runtime.ps1
#         pwsh -NoProfile -File tools\rebrand_runtime.ps1 -Verify
param(
    [string]$Path = (Join-Path $PSScriptRoot '..\RIZZ_AMD.exe'),
    [switch]$Verify
)

$Path = [System.IO.Path]::GetFullPath($Path)
if (-not (Test-Path $Path)) { throw "Not found: $Path" }

# Longest first so the 7-byte stem only catches leftovers.
$map = @(
    @{ Old = 'RAZDA4A XEN'; New = 'RIZZ AMD   ' },
    @{ Old = 'RAZDA4A_XEN'; New = 'RIZZ_AMD   ' },
    @{ Old = 'RAZDA4A-XEN'; New = 'RIZZ-AMD   ' },
    @{ Old = 'RAZDA4A';     New = 'RIZZAMD'     }
)
foreach ($m in $map) {
    if ($m.Old.Length -ne $m.New.Length) { throw "Length mismatch for $($m.Old)" }
}

$latin1 = [System.Text.Encoding]::GetEncoding(28591)
$encodings = @([System.Text.Encoding]::ASCII, [System.Text.Encoding]::Unicode)
$bytes = [System.IO.File]::ReadAllBytes($Path)
$text = $latin1.GetString($bytes)
$total = 0

if (-not $Verify) {
    foreach ($m in $map) {
        foreach ($enc in $encodings) {
            $needle = $latin1.GetString($enc.GetBytes($m.Old))
            $repl = $latin1.GetString($enc.GetBytes($m.New))
            $pattern = [System.Text.RegularExpressions.Regex]::Escape($needle)
            $count = ([System.Text.RegularExpressions.Regex]::Matches($text, $pattern)).Count
            if ($count -gt 0) {
                $text = [System.Text.RegularExpressions.Regex]::Replace($text, $pattern, $repl)
                Write-Host ("  {0,-12} [{1}] x{2}" -f $m.Old, $enc.WebName, $count)
                $total += $count
            }
        }
    }
    # The HUD credit line is one fixed-width string: rewrite the whole slot so the
    # org name can shrink without leaving gaps inside the URL.
    $creditOldText = 'RIZZ AMD    | GITHUB.COM/CROSSDUCKING/RIZZ-AMD   '
    $creditNewText = 'RIZZ AMD | GITHUB.COM/EXU9LV/RIZZ-AMD'
    if ($creditNewText.Length -gt $creditOldText.Length) { throw 'Credit replacement would overflow the string slot.' }
    $creditNewText = $creditNewText.PadRight($creditOldText.Length)
    foreach ($enc in $encodings) {
        $needle = $latin1.GetString($enc.GetBytes($creditOldText))
        $repl = $latin1.GetString($enc.GetBytes($creditNewText))
        $pattern = [System.Text.RegularExpressions.Regex]::Escape($needle)
        $count = ([System.Text.RegularExpressions.Regex]::Matches($text, $pattern)).Count
        if ($count -gt 0) {
            $text = [System.Text.RegularExpressions.Regex]::Replace($text, $pattern, $repl)
            Write-Host ("  credit line  [{0}] x{1}" -f $enc.WebName, $count)
            $total += $count
        }
    }    if ($total -gt 0) {
        [System.IO.File]::WriteAllBytes($Path, $latin1.GetBytes($text))
        Write-Host "Rebranded $total occurrence(s) in $Path"
    } else {
        Write-Host "Nothing to change - $Path is already rebranded."
    }
    $bytes = [System.IO.File]::ReadAllBytes($Path)
    $text = $latin1.GetString($bytes)
}

$failed = $false
foreach ($m in $map) {
    foreach ($enc in $encodings) {
        $needle = $latin1.GetString($enc.GetBytes($m.Old))
        $left = ([System.Text.RegularExpressions.Regex]::Matches($text, [System.Text.RegularExpressions.Regex]::Escape($needle))).Count
        if ($left -gt 0) {
            Write-Host ("  still present: {0} [{1}] x{2}" -f $m.Old, $enc.WebName, $left)
            $failed = $true
        }
    }
}
if (([System.Text.RegularExpressions.Regex]::Matches($text, [System.Text.RegularExpressions.Regex]::Escape($latin1.GetString([System.Text.Encoding]::ASCII.GetBytes("CROSSDUCKING"))))).Count -gt 0) { Write-Host "  still present: CROSSDUCKING"; $failed = $true }
if ($failed) { throw "Verification failed: old branding strings remain in $Path" }
Write-Host "Verified: no RAZDA4A / CROSSDUCKING strings remain in $Path"
