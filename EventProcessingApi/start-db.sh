#!/bin/bash

# Script to manage PostgreSQL database for EventProcessingApi
# Connection: Host=localhost;Port=5432;Database=eventprocessing;Username=postgres;Password=postgres

set -e

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

case "${1:-start}" in
  start)
    echo "Starting PostgreSQL database..."
    docker compose -f "$SCRIPT_DIR/docker-compose.yml" up -d
    echo ""
    echo "Waiting for database to be ready..."
    sleep 3

    # Wait for healthcheck
    until docker compose -f "$SCRIPT_DIR/docker-compose.yml" ps | grep -q "healthy"; do
      echo "Waiting for PostgreSQL to be healthy..."
      sleep 2
    done

    echo ""
    echo "✅ PostgreSQL is running!"
    echo ""
    echo "Connection details:"
    echo "  Host:     localhost"
    echo "  Port:     5432"
    echo "  Database: eventprocessing"
    echo "  Username: postgres"
    echo "  Password: postgres"
    echo ""
    echo "Connection string:"
    echo "  Host=localhost;Port=5432;Database=eventprocessing;Username=postgres;Password=postgres"
    echo ""
    ;;

  stop)
    echo "Stopping PostgreSQL database..."
    docker compose -f "$SCRIPT_DIR/docker-compose.yml" down
    echo "✅ PostgreSQL stopped"
    ;;

  restart)
    echo "Restarting PostgreSQL database..."
    docker compose -f "$SCRIPT_DIR/docker-compose.yml" restart
    echo "✅ PostgreSQL restarted"
    ;;

  logs)
    docker compose -f "$SCRIPT_DIR/docker-compose.yml" logs -f postgres
    ;;

  clean)
    echo "⚠️  WARNING: This will delete all database data!"
    read -p "Are you sure? (yes/no): " -r
    if [[ $REPLY == "yes" ]]; then
      echo "Stopping and removing PostgreSQL with data..."
      docker compose -f "$SCRIPT_DIR/docker-compose.yml" down -v
      echo "✅ PostgreSQL and all data removed"
    else
      echo "Cancelled"
    fi
    ;;

  psql)
    echo "Connecting to PostgreSQL with psql..."
    docker exec -it eventprocessing-postgres psql -U postgres -d eventprocessing
    ;;

  status)
    docker compose -f "$SCRIPT_DIR/docker-compose.yml" ps
    ;;

  *)
    echo "Usage: $0 {start|stop|restart|logs|clean|psql|status}"
    echo ""
    echo "Commands:"
    echo "  start   - Start PostgreSQL database (default)"
    echo "  stop    - Stop PostgreSQL database"
    echo "  restart - Restart PostgreSQL database"
    echo "  logs    - Show PostgreSQL logs"
    echo "  clean   - Stop and remove database with ALL data"
    echo "  psql    - Connect to database with psql"
    echo "  status  - Show database status"
    exit 1
    ;;
esac
