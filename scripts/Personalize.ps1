<#
  Puts your name and GitHub details into the files, once, before you publish.

  Run it from the folder of the repository:
      powershell -ExecutionPolicy Bypass -File scripts\Personalize.ps1

  It replaces these placeholders everywhere (README, LICENSE, NOTICE, CHANGELOG, source...):
      {{YOUR_NAME}}      the name in the copyright line
      {{GITHUB_USER}}    your GitHub user name
      {{REPO}}           the name of your repository (default Vitreous)

  Delete this script afterwards if you like.
#>
param(
    [string]$Name,
    [string]$GitHubUser,
    [string]$Repo = "Vitreous"
)

$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
if (-not $Name)       { $Name       = Read-Host "Your name, as it should appear in the license (for example Jane Doe)" }
if (-not $GitHubUser) { $GitHubUser = Read-Host "Your GitHub user name" }
$answer = Read-Host "Repository name [$Repo]"
if ($answer) { $Repo = $answer }

if (-not $Name -or -not $GitHubUser) { Write-Error "A name and a GitHub user name are needed."; exit 1 }

$map = @{
    '{{YOUR_NAME}}'   = $Name
    '{{GITHUB_USER}}' = $GitHubUser
    '{{REPO}}'        = $Repo
}
$utf8 = New-Object System.Text.UTF8Encoding $false
$extensions = '.md', '.yml', '.cs', '.cmd', '.ps1', '.manifest', ''
$count = 0

Get-ChildItem -Path $root -Recurse -File |
    Where-Object { $_.FullName -notmatch '\\\.git\\' -and $_.FullName -notmatch '\\scripts\\' -and $extensions -contains $_.Extension } |
    ForEach-Object {
        $text = [System.IO.File]::ReadAllText($_.FullName)
        $new = $text
        foreach ($key in $map.Keys) { $new = $new.Replace($key, $map[$key]) }
        if ($new -ne $text) {
            [System.IO.File]::WriteAllText($_.FullName, $new, $utf8)
            $count++
            Write-Host "  updated" $_.FullName.Substring($root.Length + 1)
        }
    }

Write-Host ""
Write-Host "Done: $count files updated."
Write-Host "Next: git add -A, git commit, and push (see the steps in the README of this package)."
