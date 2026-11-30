export const DATABASE_KINDS = [
  { value: 'PostgreSql', label: 'PostgreSQL', defaultPort: '5432' },
  { value: 'SqlServer', label: 'SQL Server', defaultPort: '1433' },
];

export const findDatabaseKind = (value) => DATABASE_KINDS.find((kind) => kind.value === value);
