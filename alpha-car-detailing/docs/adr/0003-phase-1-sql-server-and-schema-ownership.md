# ADR 0003 — Phase 1 SQL Server and schema ownership

## Status
Accepted

<!-- Proposed for owner review under P1-02. The Phase 1 plan already selects a single SQL Server database. This record specifies how the team will manage its schema. -->

## Context

The old SQLite draft has been removed. The developer needs a reproducible database before handing UC-01.01 to a coding agent. The three retail Booking use cases depend on a small set of customer, catalog, station and staffing records.

## Decision

Use one development database. Customer owns accounts and vehicle associations, Catalog owns package and price versions, Station Operations owns qualified capacity, and Booking owns appointments and reservations. Use cross-schema foreign keys to protect those references. The Booking runtime reads the first three schemas and writes only its own. The seed utility populates reference data with a separate development identity.

Keep ordered T-SQL migrations in `database/migrations`. The owner applies them explicitly to a selected database. Revision 001 runs in a transaction and records its version. Later schema changes receive new migration numbers. EF Core in Infrastructure can map this model. A second EF migration history or startup schema creation would give the same tables two competing owners.

## Consequences

A single transaction can protect a retail booking and its capacity. The development database can be recreated using the checked-in SQL before any API exists. When a capability gains a separate database, its references and consistency guarantees will need a new decision. Seed-only identities and staffing projections in this revision are local development fixtures.

[Migration and application instructions](../../database/README.md)
