
# Healthcare Management Platform

A full-stack healthcare engineering project demonstrating modern C#/.NET application development, layered software architecture, secure REST APIs, Angular integration and AI service integration.

## Technology Stack

- C# and .NET 10
- ASP.NET Core Web API
- Entity Framework Core
- SQLite
- Angular and TypeScript
- JWT Authentication
- Role-Based Access Control
- xUnit
- Ollama and Qwen3
- REST APIs and JSON
- Git and GitHub

## Application Architecture

The application separates responsibilities across multiple projects:

| Project | Responsibility |
|---|---|
| HealthcareManagement.Api | REST endpoints, application services, authentication and external integrations |
| HealthcareManagement.Core | Domain models, business rules and repository interfaces |
| HealthcareManagement.Data | Entity Framework Core, repositories and database persistence |
| HealthcareManagement.Tests | Unit and integration testing |
| HealthcareManagement | Original console application |
| healthcare-management-ui | Angular frontend |

## Core Engineering Features

- Layered application architecture
- Object-oriented programming
- Dependency Injection
- Repository Pattern
- LINQ and relational data processing
- Business-rule validation
- Centralised exception handling
- Structured HTTP error responses
- Strongly typed configuration
- Structured logging

## REST API Development

The API supports:

- Patient registration
- Patient lookup by NHS number
- Patient search by surname
- Patient name updates
- Patient deletion
- Duplicate patient prevention
- Business validation
- Structured HTTP responses

## Database Persistence

Entity Framework Core provides relational data persistence using SQLite.

The implementation includes:

- Database migrations
- Repository-based data access
- LINQ queries
- Change tracking
- Explicit persistence boundaries
- Duplicate record validation

## Authentication and Authorisation

- JWT bearer authentication
- Token signature validation
- Issuer and audience validation
- Token expiration validation
- Role-based authorisation
- Administrator-only operations
- Development-only token generation
- Environment-specific security configuration

## HTTP Resilience

Outbound HTTP resilience patterns include:

- Typed HttpClient
- Automatic retry configuration
- Circuit breaker integration
- Individual request timeouts
- Total operation timeouts
- External service failure handling

## Angular Frontend

The Angular frontend demonstrates:

- Component-based application development
- TypeScript data models
- Angular services and Dependency Injection
- Authenticated REST API communication
- Patient search functionality
- Asynchronous data retrieval
- Development proxy configuration

## AI Application Integration

The application integrates Ollama and the Qwen3 large language model through a dedicated AI service layer.

The implementation includes:

- Authenticated AI API endpoints
- Typed HTTP clients
- Strongly typed configuration
- Asynchronous request processing
- Cancellation token propagation
- JSON serialisation and deserialisation
- Upstream response validation
- Structured AI responses
- HTTP 502 upstream failure handling
- Structured diagnostic logging

## Automated Testing

The xUnit testing suite covers:

- Domain model validation
- Application service behaviour
- Repository integration
- REST API integration
- Database persistence
- Authentication and authorisation
- Invalid JWT scenarios
- External HTTP service integration
- AI response validation
- Upstream service failures
- Cancellation behaviour

## Troubleshooting Methodology

The project applies systematic boundary-based troubleshooting:

1. Identify application component boundaries.
2. Establish expected behaviour at each boundary.
3. Observe actual behaviour.
4. Isolate the failing component using evidence.
5. Apply a controlled correction.
6. Verify the correction through repeatable testing.

## Configuration and Security

The application uses environment-specific configuration and external JWT signing-key configuration.

Local configuration must be supplied before running the application. Ollama must be available for live AI inference.

## Project Scope

This is an independently developed engineering portfolio project using synthetic healthcare data.

It demonstrates application development, architecture, security, testing, resilience and AI integration patterns. It is not intended for live clinical use.

Azure deployment remains a future implementation objective.
