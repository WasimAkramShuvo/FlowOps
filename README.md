

\# FlowOps



\[!\[FlowOps CI](https://github.com/WasimAkramShuvo/FlowOps/actions/workflows/ci.yml/badge.svg)](https://github.com/WasimAkramShuvo/FlowOps/actions/workflows/ci.yml)



FlowOps is a work item and workflow management system built

using ASP.NET Core, Clean Architecture, PostgreSQL, and Docker.



The project demonstrates modern backend development practices,

maintainable software architecture, automated testing, and

continuous integration.



\## Technology Stack



\- .NET 10

\- ASP.NET Core Web API

\- Entity Framework Core

\- PostgreSQL

\- Docker

\- Swagger

\- xUnit

\- Moq

\- Testcontainers

\- GitHub Actions



\## Architecture



The backend follows Clean Architecture principles:



\- \*\*Domain\*\* - Business entities, enums, and business rules.

\- \*\*Application\*\* - Application services, DTOs, and interfaces.

\- \*\*Infrastructure\*\* - Database persistence and repositories.

\- \*\*API\*\* - REST endpoints and HTTP request handling.



\## Implemented Features



\- Work item CRUD operations

\- Work item status management

\- Priority management

\- Pagination

\- Filtering

\- Sorting

\- Case-insensitive keyword search

\- Input validation

\- Global exception handling

\- PostgreSQL persistence

\- Database migrations

\- Automated unit and integration testing

\- Continuous integration with GitHub Actions



\## Testing



| Test Project | Tests |

|---|---:|

| Domain Unit Tests | 11 |

| Application Unit Tests | 15 |

| Integration Tests | 30 |

| \*\*Total\*\* | \*\*56\*\* |



Integration tests use Test containers to run against a real

PostgreSQL database in an isolated Docker container.



Run all tests:



```bash

dotnet test

```



\## Continuous Integration



GitHub Actions automatically restores dependencies,

builds the solution, and executes the automated test suite

on pushes and pull requests targeting the main branch.



\## Project Status



Actively under development.



\## Upcoming Features



\- JWT authentication

\- Authorization

\- User management

\- Angular frontend

\- Dashboard and workflow management



