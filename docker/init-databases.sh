#!/bin/bash
set -e

for database in customer_service_db courier_service_db delivery_service_db notification_service_db; do
  psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname postgres \
    -c "CREATE DATABASE $database;"
done
