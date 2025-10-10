# PostgreSQL Setup Guide

Your Docker Compose setup now includes PostgreSQL for persistent game storage using Marten.

## Configuration

### Current Setup

- **Database**: `deckster`
- **User**: `deckster`
- **Password**: `deckster123`
- **Port**: `5432` (exposed to host)
- **Storage Type**: `Marten` (document database on PostgreSQL)

### What Changed

The Deckster server now uses:
- `Repo__Type=Marten` (instead of InMemory)
- Persistent storage - games survive server restarts
- PostgreSQL container runs alongside the server

## Usage

### Start Everything

```bash
./docker-server.sh --build
```

This will:
1. Start PostgreSQL container
2. Wait for it to be ready
3. Start Deckster server connected to PostgreSQL
4. Marten will auto-create necessary database tables

### Stop Everything

```bash
./docker-server.sh --down
```

Game data is preserved in the `postgres-data` volume.

## Data Management

### View PostgreSQL Logs

```bash
docker logs deckster-postgres -f
```

### Connect to PostgreSQL

```bash
# Using psql in the container
docker exec -it deckster-postgres psql -U deckster -d deckster

# Then you can run SQL commands:
\dt                    # List tables
\d+ mt_doc_*          # Show Marten document tables
SELECT * FROM mt_doc_chatroom;  # View chat room games
\q                    # Quit
```

### Backup Database

```bash
# Backup to file
docker exec deckster-postgres pg_dump -U deckster deckster > deckster_backup.sql

# Restore from file
cat deckster_backup.sql | docker exec -i deckster-postgres psql -U deckster -d deckster
```

### Reset Database (Delete All Data)

```bash
# Stop containers
./docker-server.sh --down

# Remove the volume
docker volume rm deckster_postgres-data

# Start fresh
./docker-server.sh --build
```

### View Current Games

```bash
# Connect to PostgreSQL
docker exec -it deckster-postgres psql -U deckster -d deckster

# View all document types
SELECT DISTINCT data->>'type' as game_type, count(*)
FROM mt_doc_gameobject
GROUP BY data->>'type';

# View specific game details
SELECT data FROM mt_doc_gameobject WHERE data->>'Name' = 'my-game';
```

## Switching Between InMemory and PostgreSQL

### Use PostgreSQL (Current Setup)

Already configured! Just run:
```bash
./docker-server.sh --build
```

### Use InMemory (For Testing/Development)

Edit `docker-compose.yml`:
```yaml
environment:
  - Repo__Type=InMemory
  # Comment out the connection string
```

Then restart:
```bash
./docker-server.sh --down
./docker-server.sh --build
```

## Troubleshooting

### PostgreSQL Won't Start

**Check logs:**
```bash
docker logs deckster-postgres
```

**Port 5432 already in use:**
```bash
lsof -i :5432
kill -9 <PID>
```

Or change the port in `docker-compose.yml`:
```yaml
ports:
  - "5433:5432"  # Use 5433 on host, 5432 in container
```

### Server Can't Connect to PostgreSQL

**Check if PostgreSQL is ready:**
```bash
docker exec deckster-postgres pg_isready
```

**Verify connection:**
```bash
docker exec deckster-postgres psql -U deckster -d deckster -c "SELECT version();"
```

**Server logs:**
```bash
docker logs deckster-server -f
```

### Corrupted Database

If the database gets corrupted:
```bash
./docker-server.sh --down
docker volume rm deckster_postgres-data
./docker-server.sh --build
```

### Connection String Issues

The server uses this connection string:
```
Host=postgres;Database=deckster;Username=deckster;Password=deckster123;Include Error Detail=true
```

- `Host=postgres` - container name (not localhost)
- Docker networking handles resolution

### Performance Issues

**View active connections:**
```bash
docker exec -it deckster-postgres psql -U deckster -d deckster -c "SELECT * FROM pg_stat_activity;"
```

**Check database size:**
```bash
docker exec -it deckster-postgres psql -U deckster -d deckster -c "SELECT pg_size_pretty(pg_database_size('deckster'));"
```

## Advanced Configuration

### Change PostgreSQL Version

Edit `docker-compose.yml`:
```yaml
postgres:
  image: postgres:17  # or postgres:15, etc.
```

### Add pgAdmin (Web UI)

Add to `docker-compose.yml`:
```yaml
  pgadmin:
    image: dpage/pgadmin4
    container_name: deckster-pgadmin
    environment:
      - PGADMIN_DEFAULT_EMAIL=admin@deckster.local
      - PGADMIN_DEFAULT_PASSWORD=admin
    ports:
      - "5050:80"
    networks:
      - deckster-network
```

Then access at http://localhost:5050

### Enable PostgreSQL Extensions

```bash
docker exec -it deckster-postgres psql -U deckster -d deckster

CREATE EXTENSION IF NOT EXISTS "uuid-ossp";
CREATE EXTENSION IF NOT EXISTS "hstore";
```

### Custom PostgreSQL Config

Create `postgres.conf`:
```
max_connections = 100
shared_buffers = 256MB
effective_cache_size = 1GB
```

Mount in `docker-compose.yml`:
```yaml
volumes:
  - postgres-data:/var/lib/postgresql/data
  - ./postgres.conf:/etc/postgresql/postgresql.conf
```

## Monitoring

### Real-time Query Monitoring

```sql
-- Connect to PostgreSQL
docker exec -it deckster-postgres psql -U deckster -d deckster

-- Watch queries
SELECT pid, usename, application_name, state, query
FROM pg_stat_activity
WHERE state != 'idle';
```

### Check Marten Tables

```sql
-- List all Marten tables
\dt mt_*

-- Count documents
SELECT COUNT(*) FROM mt_doc_gameobject;

-- View recent changes
SELECT * FROM mt_doc_gameobject ORDER BY mt_last_modified DESC LIMIT 10;
```

## Data Persistence

Your game data is stored in the `postgres-data` Docker volume:

**View volumes:**
```bash
docker volume ls
```

**Inspect volume:**
```bash
docker volume inspect deckster_postgres-data
```

**Location on disk:**
```bash
docker volume inspect deckster_postgres-data --format '{{.Mountpoint}}'
```

## Production Considerations

For production deployments:

1. **Change the password** in `docker-compose.yml`
2. **Use environment variables** for secrets
3. **Regular backups** (see Backup section)
4. **Monitor disk usage**
5. **Consider managed PostgreSQL** (AWS RDS, etc.)

## Quick Reference

```bash
# Start with PostgreSQL
./docker-server.sh --build

# View logs
docker logs deckster-postgres -f
docker logs deckster-server -f

# Connect to database
docker exec -it deckster-postgres psql -U deckster -d deckster

# Backup
docker exec deckster-postgres pg_dump -U deckster deckster > backup.sql

# Reset everything
./docker-server.sh --down
docker volume rm deckster_postgres-data
./docker-server.sh --build
```
