#!/bin/bash

case $1 in
  --down)
    echo "Stopping PostgreSQL..."
    docker-compose -f docker-compose.db-only.yml down
    ;;
  --logs)
    echo "Showing PostgreSQL logs..."
    docker logs deckster-postgres -f
    ;;
  --clean)
    echo "⚠️  WARNING: This will delete all database data!"
    read -p "Are you sure? (yes/no): " confirm
    if [ "$confirm" = "yes" ]; then
      echo "Cleaning database..."
      docker-compose -f docker-compose.db-only.yml down -v
      echo "Database cleaned. Run './start-db.sh' to start fresh."
    else
      echo "Cancelled."
    fi
    ;;
  --status)
    echo "=== PostgreSQL Status ==="
    docker ps | grep deckster-postgres || echo "❌ PostgreSQL is not running"
    docker exec deckster-postgres pg_isready 2>/dev/null && echo "✅ PostgreSQL is ready" || echo "❌ PostgreSQL is not ready"
    ;;
  --connect)
    echo "Connecting to PostgreSQL..."
    docker exec -it deckster-postgres psql -U deckster -d deckster
    ;;
  --backup)
    BACKUP_FILE="deckster_backup_$(date +%Y%m%d_%H%M%S).sql"
    echo "Backing up database to $BACKUP_FILE..."
    docker exec deckster-postgres pg_dump -U deckster deckster > "$BACKUP_FILE"
    echo "Backup complete: $BACKUP_FILE"
    ;;
  --help)
    echo "PostgreSQL Docker Commands"
    echo ""
    echo "Usage: ./start-db.sh [command]"
    echo ""
    echo "Commands:"
    echo "  (no args)    Start PostgreSQL"
    echo "  --down       Stop PostgreSQL"
    echo "  --logs       Show logs"
    echo "  --status     Check status"
    echo "  --connect    Connect to database"
    echo "  --backup     Backup database"
    echo "  --clean      Delete all data (requires confirmation)"
    echo "  --help       Show this help"
    ;;
  *)
    echo "Starting PostgreSQL with Docker..."
    docker-compose -f docker-compose.db-only.yml up -d
    echo ""
    echo "Waiting for PostgreSQL to be ready..."
    sleep 2

    # Wait for PostgreSQL to be ready
    for i in {1..30}; do
      if docker exec deckster-postgres pg_isready -U deckster > /dev/null 2>&1; then
        echo "✅ PostgreSQL is ready!"
        echo ""
        echo "Database connection details:"
        echo "  Host:     localhost"
        echo "  Port:     5432"
        echo "  Database: deckster"
        echo "  User:     deckster"
        echo "  Password: deckster123"
        echo ""
        echo "Now run the server with: ./server.sh"
        exit 0
      fi
      sleep 1
    done

    echo "⚠️  PostgreSQL took longer than expected to start"
    echo "Check logs with: ./start-db.sh --logs"
esac
