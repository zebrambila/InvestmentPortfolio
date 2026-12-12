-- Cria o usuário restrito da API e troca as senhas. Executar uma única vez, como superusuário:
--   psql -h localhost -U postgres -d InvestmentPortfolio -f scripts/criar-usuario-app.sql
-- As senhas são digitadas no prompt do psql e não ficam neste arquivo.
-- Migrations (dotnet ef database update) continuam exigindo o usuário dono das tabelas.
\set ON_ERROR_STOP on

CREATE ROLE investment_app LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE;

GRANT CONNECT ON DATABASE "InvestmentPortfolio" TO investment_app;
GRANT USAGE ON SCHEMA public TO investment_app;
GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO investment_app;

-- Vale para tabelas criadas depois por quem executa este script (novas migrations).
ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO investment_app;

\echo 'Senha do usuário da API (investment_app):'
\password investment_app

\echo 'Nova senha do superusuário postgres (a anterior está no histórico do Git):'
\password postgres
