psql -v ON_ERROR_STOP=1 -v senha="$ECOMMERCE_READER_PASSWORD" --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" <<'SQL'
CREATE ROLE loja_leitura LOGIN PASSWORD :'senha';
GRANT CONNECT ON DATABASE ecommerce TO loja_leitura;
GRANT USAGE ON SCHEMA loja TO loja_leitura;
GRANT SELECT ON ALL TABLES IN SCHEMA loja TO loja_leitura;
ALTER DEFAULT PRIVILEGES IN SCHEMA loja GRANT SELECT ON TABLES TO loja_leitura;
ALTER ROLE loja_leitura SET default_transaction_read_only = on;
SQL
