#!/bin/bash

GREEN='\033[0;32m'
BLUE='\033[0;34m'
NC='\033[0m'

echo -e "${BLUE}=== Quick Database Initialization ===${NC}\n"

# Start containers if not running
docker-compose up -d

# Wait a reasonable time for all to start
echo "Waiting for containers to start (30 seconds)..."
sleep 30

# Run SQL Server fix
./scripts/fix-sqlserver.sh

# Check final status
echo -e "\n${BLUE}=== Final Status ===${NC}"
./scripts/check-status.sh
