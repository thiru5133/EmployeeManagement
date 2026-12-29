using 'main.bicep'

param appPrefix = 'empapi'
param environmentName = 'dev'
param sqlAdminLogin = 'sqladminuser'

// Read secrets from environment variables at deploy time (never commit real values!)
param sqlAdminPassword = readEnvironmentVariable('SQL_ADMIN_PASSWORD')
param jwtSigningKey = readEnvironmentVariable('JWT_SIGNING_KEY')
