# Task Manager – Project documentation

## Architecture: Clean Architecture

Backend follows **Clean Architecture** with four layers:

### 1. Domain (TaskManager.Domain)
- **Entities**: Board, Column, TaskItem, BoardMember, Comment, Tag, Attachment
- **Enums**: TaskPriority, BoardMemberRole
- No dependencies on other projects

### 2. Application (TaskManager.Application)
- **DTOs**: Request/response models (Auth, Board, Column, Task)
- **Interfaces**: IUnitOfWork, IBoardRepository, IColumnRepository, ITaskRepository, IBoardMemberRepository, ICommentRepository, IAttachmentRepository, ITagRepository, IBoardAuthorizationService, IJwtTokenGenerator, ITaskHubNotifier, IUserStore, IFileStorage
- **Application services**: IAuthService/AuthService, IBoardService/BoardService, IColumnService/ColumnService, ITaskService/TaskService
- Depends only on **Domain**

### 3. Infrastructure (TaskManager.Infrastructure)
- **Persistence**: ApplicationDbContext, UnitOfWork, repository implementations
- **Identity**: ApplicationUser (ASP.NET Identity)
- **Services**: BoardAuthorizationService, JwtTokenGenerator, UserStore, FileStorage
- Implements Application interfaces
- Depends on **Application** and **Domain**

### 4. WebApi (TaskManager.WebApi)
- **Controllers**: AuthController, BoardsController, ColumnsController, TasksController (thin, call application services)
- **Hubs**: TaskHub (SignalR), TaskHubNotifier (implements ITaskHubNotifier)
- **Program.cs**: DI registration, middleware, migrations
- Depends on **Application** and **Infrastructure**

## Dependency rule
- Dependencies point **inward**: WebApi → Infrastructure, Application; Infrastructure → Application, Domain; Application → Domain
- Domain has no dependencies
- Application does not reference Infrastructure or WebApi

## Key endpoints
- `POST /api/auth/register`, `POST /api/auth/login` – no auth
- Boards: `GET/POST /api/boards`, `GET/PUT/DELETE /api/boards/{id}`, members: `POST/DELETE/PUT .../members`
- Columns: `GET/POST /api/boards/{boardId}/columns`, `PUT/DELETE /api/columns/{id}`, `PATCH /api/columns/reorder`
- Tasks: `GET/POST /api/columns/{columnId}/tasks`, `GET/PUT/DELETE /api/tasks/{id}`, `PATCH .../move`, `POST .../comments`, `POST .../attachments`

## SignalR
- Hub: `/taskhub`, methods: JoinBoard, LeaveBoard, UserTyping
- ITaskHubNotifier (WebApi): TaskCreated, TaskUpdated, TaskDeleted, TaskMoved, ColumnUpdated, ColumnDeleted, CommentAdded

## Running
- **API**: from solution root, run `dotnet run --project src/TaskManager.WebApi` (or set WebApi as startup). API: http://localhost:5000, Swagger: http://localhost:5000/swagger. In Development, opening http://localhost:5000/ redirects to Swagger.
- **Migrations**: `dotnet ef database update --project src/TaskManager.Infrastructure --startup-project src/TaskManager.WebApi`

## Conventions
- Commit after each task (per project rules)
- iOS instrumentation via `print` where applicable
