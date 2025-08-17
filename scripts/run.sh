#!/bin/bash

# Script to run the API with a specific provider

if [ $# -eq 0 ]; then
    echo "Usage: $0 <provider>"
    echo "Available providers: PostgreSQL, MySQL, SqlServer, MariaDB, SQLite"
    exit 1
fi

PROVIDER=$1
API_DIR="DataAccess.Example.Api"

echo "Switching to $PROVIDER provider..."

# Update appsettings.json
cd $API_DIR
jq ".Database.Provider = \"$PROVIDER\"" appsettings.json > tmp.json && mv tmp.json appsettings.json

echo "Starting API with $PROVIDER..."
dotnet run
