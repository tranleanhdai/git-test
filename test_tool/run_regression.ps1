cd "$PSScriptRoot\ApiRegression.Tests"

dotnet test --logger "trx;LogFileName=test-results.trx"

reportgenerator "-reports:TestResults\**\*.trx" "-targetdir:TestResults\html" "-reporttypes:Html"

start .\TestResults\html\index.html