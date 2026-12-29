#!/bin/sh
# Render supplies the database as separate values; Npgsql wants one connection string.
if [ -z "$ConnectionStrings__FydaHealth" ] && [ -n "$PGHOST" ]; then
  export ConnectionStrings__FydaHealth="Host=$PGHOST;Port=${PGPORT:-5432};Database=$PGDATABASE;Username=$PGUSER;Password=$PGPASSWORD"
fi
exec dotnet FydaHealth.Api.dll
