dotnet build "$PSScriptRoot/../../src/Vogen/Vogen.csproj" -c Release -p:RoslynVersion=roslyn4.12
if ($LASTEXITCODE) { throw 'Generator build failed' }

foreach ($nullable in 'enable', 'disable') {
    foreach ($omit in 'true', 'false') {
        dotnet build "$PSScriptRoot/Caller" -p:ProducerNullable=$nullable -p:OmitFactory=$omit --no-incremental
        if ($LASTEXITCODE) { throw "Nullable=$nullable, OmitFactory=$omit failed" }
    }
}