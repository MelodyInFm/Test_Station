[CmdletBinding()]
param(
    [string] $RepositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
)

$ErrorActionPreference = 'Stop'
$SourceRepository = 'https://github.com/red-star-server/RedStar.git'
$SourceCommit = '3f960235758e4588d6407f2a346b0a646ff31b58'
$SourceDirectory = Join-Path $env:TEMP "ss14-russian-locale-$SourceCommit"

if (-not (Get-Command git -ErrorAction SilentlyContinue)) {
    throw 'Git не найден. Установите Git for Windows и повторите запуск.'
}

if ((Test-Path $SourceDirectory) -and -not (Test-Path (Join-Path $SourceDirectory '.git'))) { Remove-Item -LiteralPath $SourceDirectory -Recurse -Force }

if (-not (Test-Path (Join-Path $SourceDirectory '.git'))) {
    git clone --filter=blob:none --no-checkout --depth 1 $SourceRepository $SourceDirectory
    if ($LASTEXITCODE -ne 0) { throw 'Не удалось скачать репозиторий с русским переводом.' }
}

git -C $SourceDirectory fetch --depth 1 origin $SourceCommit
if ($LASTEXITCODE -ne 0) { throw 'Не удалось получить зафиксированную версию русской локализации.' }

git -C $SourceDirectory sparse-checkout init --cone
if ($LASTEXITCODE -ne 0) { throw 'Не удалось настроить выборочное получение файлов.' }
git -C $SourceDirectory sparse-checkout set Resources/Locale/ru-RU
if ($LASTEXITCODE -ne 0) { throw 'Не удалось выбрать каталог русской локализации.' }
git -C $SourceDirectory checkout --detach $SourceCommit
if ($LASTEXITCODE -ne 0) { throw 'Не удалось переключиться на зафиксированную версию перевода.' }

$EnglishRoot = Join-Path $RepositoryRoot 'Resources/Locale/en-US'
$RussianSourceRoot = Join-Path $SourceDirectory 'Resources/Locale/ru-RU'
$RussianTargetRoot = Join-Path $RepositoryRoot 'Resources/Locale/ru-RU'
$Preserve = @('medical/components/health-analyzer-component.ftl')
$Copied = 0
$Missing = [System.Collections.Generic.List[string]]::new()

Get-ChildItem -Path $EnglishRoot -Filter '*.ftl' -File -Recurse | ForEach-Object {
    $Relative = $_.FullName.Substring($EnglishRoot.TrimEnd([char]92).Length + 1).Replace([string][char]92, '/')
    if ($Preserve -contains $Relative) { return }

    $SourceFile = Join-Path $RussianSourceRoot $Relative
    $TargetFile = Join-Path $RussianTargetRoot $Relative

    if (-not (Test-Path $SourceFile -PathType Leaf)) {
        $Missing.Add($Relative)
        return
    }

    $TargetDirectory = Split-Path $TargetFile -Parent
    New-Item -ItemType Directory -Path $TargetDirectory -Force | Out-Null
    Copy-Item -LiteralPath $SourceFile -Destination $TargetFile -Force
    $Copied++
}

if ($Missing.Count -gt 0) {
    Write-Warning ("Не найдены переводы для {0} файлов: {1}" -f $Missing.Count, ($Missing -join ', '))
}

$AnalyzerTranslation = Join-Path $RussianTargetRoot 'medical/components/health-analyzer-component.ftl'
$BodyCommandsTranslation = Join-Path $RussianTargetRoot 'body/commands.ftl'
if (-not (Test-Path $AnalyzerTranslation)) { throw 'Не найден собственный перевод медицинского анализатора.' }
if (-not (Test-Path $BodyCommandsTranslation)) { throw 'Не найден перевод команд анатомической системы.' }

Write-Host "Импортировано русских файлов локализации: $Copied" -ForegroundColor Green
Write-Host "Английских файлов локализации: $((Get-ChildItem $EnglishRoot -Filter '*.ftl' -File -Recurse).Count)"
Write-Host 'Собственные переводы медицинского анализатора и анатомической системы сохранены.'
Write-Host 'Проверьте git status, затем соберите и запустите клиент для проверки интерфейса.'
