# Architecture

## Current Request Flow
React -> HTTP Fetch -> ASP.NET Core Controller -> JSON Response

## Planned Architecture
React -> API Services -> Controllers -> Business Services
-> EF Core DbContext -> PostgreSQL

## Development Ports
Backend: 5000
Frontend: 5173
PostgreSQL: 5432

## Design Decisions
- Layered architecture
- Backend-controlled authorization
- UTC timestamps for examination scheduling
- Centralized exception handling
- Restricted development CORS
