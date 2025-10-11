#!/bin/bash

# Texas Hold'em Test Runner Script
# Usage: ./texasholdem-test.sh [number_of_bots]

# Colors for output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
NC='\033[0m' # No Color

echo -e "${GREEN}==================================${NC}"
echo -e "${GREEN}Texas Hold'em Test Runner${NC}"
echo -e "${GREEN}==================================${NC}"

# Default number of bots
BOTS=${1:-8}

# Check if server is running
if ! nc -z localhost 13992 2>/dev/null; then
    echo -e "${YELLOW}⚠️  Server not detected on localhost:13992${NC}"
    echo -e "${YELLOW}   Starting server in background...${NC}"

    # Start server in background
    cd src/Deckster.Server
    dotnet run > /tmp/deckster-server.log 2>&1 &
    SERVER_PID=$!
    cd ../..

    echo -e "${YELLOW}   Waiting for server to start...${NC}"

    # Wait for server to be ready
    for i in {1..30}; do
        if nc -z localhost 13992 2>/dev/null; then
            echo -e "${GREEN}✓  Server started successfully (PID: $SERVER_PID)${NC}"
            break
        fi
        sleep 1
    done

    if ! nc -z localhost 13992 2>/dev/null; then
        echo -e "${RED}✗  Failed to start server${NC}"
        echo -e "${RED}   Check /tmp/deckster-server.log for details${NC}"
        exit 1
    fi
else
    echo -e "${GREEN}✓  Server already running on localhost:13992${NC}"
fi

echo ""
echo -e "${YELLOW}Starting test with $BOTS bots...${NC}"
echo ""

# Run the test client
cd src/Deckster.TexasHoldEm.SampleClient
dotnet run -- --test $BOTS
EXIT_CODE=$?

# If we started the server, offer to stop it
if [ ! -z "$SERVER_PID" ]; then
    echo ""
    read -p "Stop the server? (y/n) " -n 1 -r
    echo ""
    if [[ $REPLY =~ ^[Yy]$ ]]; then
        kill $SERVER_PID
        echo -e "${GREEN}✓  Server stopped${NC}"
    else
        echo -e "${YELLOW}   Server still running (PID: $SERVER_PID)${NC}"
        echo -e "${YELLOW}   To stop it later: kill $SERVER_PID${NC}"
    fi
fi

exit $EXIT_CODE