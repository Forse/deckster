Clear-Host
Write-Host "Running Deckster.ChatRoom.SampleClient"
Push-Location src/Deckster.ChatRoom.SampleClient

try {
    dotnet run
} finally {
    Pop-Location
}
