<div align="center">



\# 🚀 FlowOps



\*\*Work Item \& Workflow Management System\*\*



Clean Architecture · Modern .NET · Automated Testing



\[!\[FlowOps CI](https://github.com/WasimAkramShuvo/FlowOps/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/WasimAkramShuvo/FlowOps/actions/workflows/ci.yml)

!\[Tests](https://img.shields.io/badge/tests-56%20passed-brightgreen)

!\[Status](https://img.shields.io/badge/status-in%20development-blue)



!\[.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet\&logoColor=white)

!\[C#](https://img.shields.io/badge/C%23-512BD4)

!\[PostgreSQL](https://img.shields.io/badge/PostgreSQL-336791?logo=postgresql\&logoColor=white)

!\[Docker](https://img.shields.io/badge/Docker-2496ED?logo=docker\&logoColor=white)

!\[GitHub Actions](https://img.shields.io/badge/GitHub\_Actions-2088FF?logo=githubactions\&logoColor=white)



</div>



\---



\## Overview



FlowOps is a work item and workflow management system built with ASP.NET Core, PostgreSQL and Clean Architecture. It demonstrates maintainable backend development, REST API design, database persistence and automated software testing.



\## Implemented Features



\- Work item creation, retrieval, updates and deletion

\- Status and priority management

\- Pagination, filtering and deterministic sorting

\- Case-insensitive keyword search

\- Input validation and global exception handling

\- PostgreSQL persistence and EF Core migrations

\- Unit and integration testing

\- Continuous integration with GitHub Actions



\## Technology Stack



| Area | Technologies |

| --- | --- |

| Backend | C#, .NET 10, ASP.NET Core Web API |

| Persistence | Entity Framework Core, PostgreSQL |

| Infrastructure | Docker, Docker Compose |

| API documentation | Swagger / OpenAPI |

| Testing | xUnit, Moq, Testcontainers |

| CI | GitHub Actions |



\## Architecture



```mermaid

flowchart TD

&#x20;   API\[API Layer] --> APP\[Application Layer]

&#x20;   API --> INF\[Infrastructure Layer]

&#x20;   APP --> DOM\[Domain Layer]

&#x20;   INF --> APP

&#x20;   INF --> DOM

&#x20;   INF --> DB\[(PostgreSQL)]

```



The arrows represent dependencies and database access. Business rules remain independent of infrastructure.



| Layer | Responsibility |

| --- | --- |

| Domain | Entities, enums and business rules |

| Application | Services, DTOs, interfaces and query models |

| Infrastructure | EF Core, repositories and database access |

| API | REST controllers, HTTP responses and exception handling |



\## Project Structure



```text

FlowOps/

├── .github/workflows/ci.yml

├── src/

│   ├── FlowOps.API/

│   ├── FlowOps.Application/

│   ├── FlowOps.Domain/

│   └── FlowOps.Infrastructure/

├── tests/

│   ├── FlowOps.Application.Tests/

│   ├── FlowOps.Domain.Tests/

│   └── FlowOps.Integration.Tests/

├── docker-compose.yml

└── FlowOps.slnx

```



\## Testing \& Quality Assurance



| Test suite | Tests |

| --- | ---: |

| Domain unit tests | 11 |

| Application unit tests | 15 |

| PostgreSQL integration tests | 30 |

| \*\*Total\*\* | \*\*56\*\* |



Integration tests use Testcontainers to provision a temporary PostgreSQL database in Docker and exercise the API against real database persistence.



\### Run the tests locally



Prerequisites: .NET 10 SDK and a running Docker engine (Docker Desktop on Windows).



```bash

git clone https://github.com/WasimAkramShuvo/FlowOps.git

cd FlowOps

dotnet restore

dotnet test

```



\## Continuous Integration



GitHub Actions automatically restores dependencies, builds the solution in Release configuration and runs the test suite on pushes to `main` and pull requests targeting `main`.



\[View CI workflow runs](https://github.com/WasimAkramShuvo/FlowOps/actions/workflows/ci.yml)



\## Development Roadmap



\- \[x] Clean Architecture foundation

\- \[x] PostgreSQL and Docker setup

\- \[x] REST API and work item CRUD

\- \[x] Pagination, filtering, sorting and search

\- \[x] Validation and global exception handling

\- \[x] Unit and integration tests

\- \[x] GitHub Actions CI

\- \[ ] JWT authentication and authorization

\- \[ ] User management

\- \[ ] Angular frontend

\- \[ ] Dashboard and workflow management



\---



<div align="center">



\*\*FlowOps — Actively under development\*\*



</div>



