#!/bin/bash

# Development startup script - starts everything you need

case $1 in
  --stop)
    echo "Stopping all services..."
    ./start-db.sh --down
    echo "All services stopped."
    ;;
  --status)
    echo "=== Service Status ==="
    echo ""
    echo "PostgreSQL:"
    ./start-db.sh --status
    echo ""
    echo "Server:"
    curl -s http://localhost:13992/chatroom > /dev/null && echo "✅ Server is running" || echo "❌ Server is not running"
    echo ""
    echo "Web Client:"
    curl -s http://localhost:3000 > /dev/null && echo "✅ Web client is running" || echo "❌ Web client is not running"
    ;;
  --help)
    echo "Deckster Development Helper"
    echo ""
    echo "Usage: ./dev.sh [command]"
    echo ""
    echo "Commands:"
    echo "  (no args)  Show startup instructions"
    echo "  --stop     Stop all services"
    echo "  --status   Check status of all services"
    echo "  --help     Show this help"
    echo ""
    echo "Manual startup (recommended):"
    echo "  Terminal 1: ./start-db.sh"
    echo "  Terminal 2: ./server.sh"
    echo "  Terminal 3: ./webclient.sh"
    ;;
  *)
    echo "╔════════════════════════════════════════════════════════════╗"
    echo "║           Deckster Development Environment                 ║"
    echo "╚════════════════════════════════════════════════════════════╝"
    echo ""
    echo "To start development, open 3 terminals and run:"
    echo ""
    echo "📦 Terminal 1 - PostgreSQL:"
    echo "   ./start-db.sh"
    echo ""
    echo "🖥️  Terminal 2 - Server:"
    echo "   ./server.sh"
    echo ""
    echo "🌐 Terminal 3 - Web Client:"
    echo "   ./webclient.sh"
    echo ""
    echo "────────────────────────────────────────────────────────────"
    echo ""
    echo "Once running:"
    echo "  Server:     http://localhost:13992"
    echo "  Swagger:    http://localhost:13992/swagger"
    echo "  Web Client: http://localhost:3000"
    echo ""
    echo "────────────────────────────────────────────────────────────"
    echo ""
    echo "Quick commands:"
    echo "  ./dev.sh --status   Check what's running"
    echo "  ./dev.sh --stop     Stop everything"
    echo "  ./dev.sh --help     Show all options"
    echo ""
    echo "First time setup:"
    echo "  1. Install .NET 9.0: brew install --cask dotnet-sdk"
    echo "  2. Install web deps: cd web-client && npm install"
    echo ""
    echo "See QUICKSTART_NATIVE.md for detailed instructions."
    echo ""
esac
