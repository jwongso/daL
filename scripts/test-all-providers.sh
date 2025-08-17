#!/bin/bash

# Colors for output
GREEN='\033[0;32m'
BLUE='\033[0;34m'
YELLOW='\033[0;33m'
RED='\033[0;31m'
NC='\033[0m' # No Color

API_URL="http://localhost:5000"
API_DIR="../DataAccess.Example.Api"

echo -e "${BLUE}=== DataAccess Library - Multi-Provider Test ===${NC}\n"

# Function to test a provider
test_provider() {
    local provider=$1
    echo -e "${YELLOW}Testing $provider...${NC}"

    # Update appsettings.json
    cd $API_DIR
    jq ".Database.Provider = \"$provider\"" appsettings.json > tmp.json && mv tmp.json appsettings.json

    # Start the API in background
    dotnet run > /dev/null 2>&1 &
    API_PID=$!

    # Wait for API to start
    sleep 5

    # Test connection
    echo -e "  Testing connection..."
    response=$(curl -s "$API_URL/api/databaseinfo/test-connection")
    if echo "$response" | jq -e '.connected == true' > /dev/null; then
        echo -e "  ${GREEN}✓${NC} Connection successful"
        version=$(echo "$response" | jq -r '.version' | head -n1)
        echo -e "  Version: ${version:0:50}..."
    else
        echo -e "  ${RED}✗${NC} Connection failed"
        echo "$response" | jq '.error'
    fi

    # Create a test user
    echo -e "  Creating test user..."
    user_data="{\"email\":\"test.$provider@example.com\",\"firstName\":\"Test\",\"lastName\":\"$provider\",\"isActive\":true}"
    response=$(curl -s -X POST "$API_URL/api/users" \
        -H "Content-Type: application/json" \
        -d "$user_data")

    if echo "$response" | jq -e '.id' > /dev/null; then
        echo -e "  ${GREEN}✓${NC} User created successfully"
    else
        echo -e "  ${YELLOW}!${NC} User might already exist or error occurred"
    fi

    # Get database stats
    echo -e "  Getting database stats..."
    response=$(curl -s "$API_URL/api/databaseinfo/stats")
    if echo "$response" | jq -e '.statistics' > /dev/null; then
        total=$(echo "$response" | jq -r '.statistics.totalUsers')
        active=$(echo "$response" | jq -r '.statistics.activeUsers')
        echo -e "  ${GREEN}✓${NC} Stats: Total users: $total, Active: $active"
    else
        echo -e "  ${RED}✗${NC} Failed to get stats"
    fi

    # Stop the API
    kill $API_PID 2>/dev/null
    wait $API_PID 2>/dev/null

    echo -e "${GREEN}$provider test completed${NC}\n"
    sleep 2
}

# Start Docker containers
echo -e "${BLUE}Starting Docker containers...${NC}"
docker-compose up -d

echo -e "${BLUE}Waiting for databases to be ready...${NC}"
sleep 15

# Test each provider
for provider in PostgreSQL MySQL SqlServer MariaDB SQLite; do
    test_provider $provider
done

echo -e "${GREEN}=== All tests completed ===${NC}"

# Restore original settings
cd $API_DIR
jq ".Database.Provider = \"PostgreSQL\"" appsettings.json > tmp.json && mv tmp.json appsettings.json

echo -e "${BLUE}To stop Docker containers, run: docker-compose down${NC}"
