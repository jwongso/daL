#!/bin/bash

echo "Starting benchmark environment..."

# Start databases
docker-compose up -d

# Wait for databases to be ready
echo "Waiting for databases to initialize..."
sleep 20

# Run the API
cd DataAccess.Example.Api
dotnet run --urls "http://localhost:5000;https://localhost:5001"
