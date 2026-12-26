@echo off
setlocal
cd /d "%~dp0"

set "PROJECT=Content.IntegrationTests\Content.IntegrationTests.csproj"
set "FILTER_PREFIX=Content.IntegrationTests.Tests.Body.AnatomicalPartSystemTest"
set "FAILED=0"

if not exist "%PROJECT%" (
    echo ERROR: Run this script from the Test_Station repository.
    exit /b 2
)

echo.
echo [1/5] Building only Content.IntegrationTests and its project dependencies...
set "BUILD_LOG=%TEMP%\Test_Station_PhysiologicalHealth_Build.log"
dotnet build "%PROJECT%" --configuration DebugOpt --verbosity minimal > "%BUILD_LOG%" 2>&1
if errorlevel 1 (
    echo BUILD FAILED. Relevant errors:
    findstr /i /c:": error " /c:"error " "%BUILD_LOG%"
    echo Full build log: "%BUILD_LOG%"
    exit /b 1
)
echo Build passed.

call :RunTest TraumaAccumulatesAndTreatmentRepairs
call :RunTest SelectedProjectileZoneLocalizesTrauma
call :RunTest LegTraumaReducesMovementSpeed
call :RunTest LocalWoundContributesToBloodstreamTick

echo.
if "%FAILED%"=="1" (
    echo One or more physiological-health tests failed. See logs listed above.
    exit /b 1
)
echo All four physiological-health tests passed.
exit /b 0

:RunTest
set "TEST_NAME=%~1"
set "TEST_LOG=%TEMP%\Test_Station_PhysiologicalHealth_%~1.log"
echo.
echo [TEST] %TEST_NAME%
dotnet test "%PROJECT%" --configuration DebugOpt --no-build --filter "FullyQualifiedName=%FILTER_PREFIX%.%TEST_NAME%" --logger "console;verbosity=minimal" > "%TEST_LOG%" 2>&1
if errorlevel 1 (
    set "FAILED=1"
    echo FAILED: %TEST_NAME%
    findstr /i /c:"Failed" /c:"Error Message" /c:"Exception" /c:"TESTRUNABORT" /c:"error " "%TEST_LOG%"
    echo Full test log: "%TEST_LOG%"
) else (
    echo Passed: %TEST_NAME%
)
exit /b 0
