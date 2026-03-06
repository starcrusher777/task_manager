# Task Manager (Trello-like)

Kanban-style task board with real-time updates (SignalR), JWT authentication, and drag-and-drop.

**Stack:** ASP.NET Core 9 (C#), Next.js 14 (TypeScript), SQL Server, SignalR, TailwindCSS.

---

## Architecture

The backend follows **Clean Architecture**: four layers with dependencies pointing inward (toward the domain).

```mermaid
flowchart TB
    subgraph WebApi["WebApi (Presentation)"]
        Controllers[Controllers]
        TaskHub[SignalR TaskHub]
    end

    subgraph Infrastructure["Infrastructure"]
        DbContext[ApplicationDbContext]
        Repositories[Repositories]
        Identity[Identity / JWT]
    end

    subgraph Application["Application"]
        Services[Application Services]
        Interfaces[Interfaces]
        DTOs[DTOs]
    end

    subgraph Domain["Domain"]
        Entities[Entities]
        Enums[Enums]
    end

    WebApi --> Application
    WebApi --> Infrastructure
    Infrastructure --> Application
    Application --> Domain
```

| Layer | Project | Contents |
|-------|---------|----------|
| **Domain** | `TaskManager.Domain` | Entities (Board, Column, TaskItem, BoardMember, Comment, Tag, Attachment), enums (TaskPriority, BoardMemberRole). No dependencies. |
| **Application** | `TaskManager.Application` | DTOs, repository and service interfaces (IUnitOfWork, IBoardRepository, ITaskHubNotifier, IUserStore, etc.), application layer (AuthService, BoardService, ColumnService, TaskService). Depends only on Domain. |
| **Infrastructure** | `TaskManager.Infrastructure` | EF Core (ApplicationDbContext, migrations), repositories, ASP.NET Identity (ApplicationUser), JwtTokenGenerator, UserStore, FileStorage. Implements Application interfaces. |
| **WebApi** | `TaskManager.WebApi` | API controllers, SignalR hub, DI and middleware registration. Thin layer over Application. |

Dependency rule: **Domain** has no dependencies; **Application** depends only on Domain; **Infrastructure** and **WebApi** do not reference each other; both depend on Application.

---

## ER Diagram

Data model (users from ASP.NET Identity, rest from domain):

```mermaid
erDiagram
    ApplicationUser ||--o{ Board : "OwnerId"
    ApplicationUser ||--o{ BoardMember : "UserId"
    ApplicationUser ||--o{ TaskItem : "CreatedById, AssignedToId"
    ApplicationUser ||--o{ Comment : "UserId"
    ApplicationUser ||--o{ Attachment : "UploadedById"

    Board ||--o{ Column : "BoardId"
    Board ||--o{ BoardMember : "BoardId"
    Board ||--o{ Tag : "BoardId"

    Column ||--o{ TaskItem : "ColumnId"

    TaskItem ||--o{ Comment : "TaskId"
    TaskItem ||--o{ Attachment : "TaskId"
    TaskItem }o--o{ Tag : "TaskItemTag M:N"

    ApplicationUser {
        string Id PK
        string Email
        string UserName
        string DisplayName
    }

    Board {
        guid Id PK
        string Name
        string Description
        string OwnerId FK
        datetime CreatedAt
        datetime UpdatedAt
        bool IsArchived
    }

    Column {
        guid Id PK
        guid BoardId FK
        string Name
        int Position
        int TaskLimit
        datetime CreatedAt
    }

    TaskItem {
        guid Id PK
        guid ColumnId FK
        string Title
        string Description
        int Position
        enum Priority
        datetime DueDate
        string CreatedById FK
        string AssignedToId FK
        datetime CreatedAt
        datetime UpdatedAt
    }

    BoardMember {
        guid Id PK
        guid BoardId FK
        string UserId FK
        enum Role
        datetime JoinedAt
    }

    Comment {
        guid Id PK
        guid TaskId FK
        string UserId FK
        string Content
        datetime CreatedAt
        datetime UpdatedAt
    }

    Tag {
        guid Id PK
        guid BoardId FK
        string Name
        string Color
    }

    Attachment {
        guid Id PK
        guid TaskId FK
        string FileName
        string FileUrl
        long FileSize
        string UploadedById FK
        datetime UploadedAt
    }
```

---

## API Description

Base URL: `http://localhost:5000/api`. All endpoints except auth require the `Authorization: Bearer <token>` header.

### Authentication

| Method | Path | Description | Body |
|--------|------|-------------|------|
| POST | `/auth/register` | Register | `{ "email", "password", "confirmPassword", "displayName?" }` |
| POST | `/auth/login` | Login | `{ "email", "password" }` |

Response: `{ "token", "userId", "email", "displayName", "expiresAt" }`.

### Boards

| Method | Path | Description |
|--------|------|-------------|
| GET | `/boards` | List boards for the current user |
| GET | `/boards/{id}` | Get board by id (columns, tasks, members) |
| POST | `/boards` | Create board — `{ "name", "description?" }` |
| PUT | `/boards/{id}` | Update — `{ "name?", "description?", "isArchived?" }` |
| DELETE | `/boards/{id}` | Archive board |
| POST | `/boards/{id}/members` | Add member — `{ "userId", "role" }` (Owner/Admin/Member/Viewer) |
| DELETE | `/boards/{id}/members/{userId}` | Remove member |
| PUT | `/boards/{id}/members/{userId}/role` | Update role — `{ "role" }` |

### Columns

| Method | Path | Description |
|--------|------|-------------|
| GET | `/boards/{boardId}/columns` | All columns for a board |
| POST | `/boards/{boardId}/columns` | Create column — `{ "name", "position?", "taskLimit?" }` |
| PUT | `/columns/{id}` | Update — `{ "name?", "position?", "taskLimit?" }` |
| DELETE | `/columns/{id}` | Delete column |
| PATCH | `/columns/reorder` | Reorder — `{ "columnOrders": [ { "columnId", "position" } ] }` |

### Tasks

| Method | Path | Description |
|--------|------|-------------|
| GET | `/columns/{columnId}/tasks` | Tasks in a column |
| GET | `/tasks/{id}` | Get task by id (with comments, attachments, tags) |
| POST | `/columns/{columnId}/tasks` | Create task — `{ "title", "description?", "priority?", "dueDate?", "assignedToId?", "tagIds?" }` |
| PUT | `/tasks/{id}` | Update task |
| DELETE | `/tasks/{id}` | Delete task |
| PATCH | `/tasks/{id}/move` | Move to another column — `{ "targetColumnId", "position" }` |
| POST | `/tasks/{id}/comments` | Add comment — `{ "content" }` |
| POST | `/tasks/{id}/attachments` | Upload file (multipart, field `formFile`) |

Task priority: `Low`, `Medium`, `High`, `Critical`.  
Swagger: **http://localhost:5000/swagger**.

### SignalR

- **Hub URL:** `http://localhost:5000/taskhub`
- **Client methods:** `JoinBoard(boardId)`, `LeaveBoard(boardId)`, `UserTyping(boardId, taskId)`
- **Server events:** `TaskCreated`, `TaskUpdated`, `TaskDeleted`, `TaskMoved`, `ColumnUpdated`, `ColumnDeleted`, `CommentAdded`, `UserTyping`

---

## How to Run

### Prerequisites

- .NET 9 SDK  
- Node.js 20+  
- SQL Server (local or Docker)

### 1. Backend

From the repository root:

```bash
dotnet restore
dotnet run --project src/TaskManager.WebApi
```

Or open `Task Manager.sln` in Visual Studio / Rider and set **TaskManager.WebApi** as the startup project.

- API: **http://localhost:5000**  
- Swagger: **http://localhost:5000/swagger**

The database connection string is in `src/TaskManager.WebApi/appsettings.Development.json` (default: local SQL Server, database `TaskManager`). In Development, migrations are applied automatically on startup.

To apply migrations manually:

```bash
dotnet ef database update --project src/TaskManager.Infrastructure --startup-project src/TaskManager.WebApi
```

### 2. Frontend

```bash
cd client
cp .env.local.example .env.local
npm install
npm run dev
```

- App: **http://localhost:3000**

In `.env.local`, adjust if needed:

- `NEXT_PUBLIC_API_URL=http://localhost:5000`
- `NEXT_PUBLIC_SIGNALR_URL=http://localhost:5000/taskhub`

### 3. First Run

1. Open http://localhost:3000 (redirects to `/boards` or `/login`).  
2. Register at `/register`, then sign in.  
3. Create a board, add columns and tasks; drag tasks between columns — changes sync in real time via SignalR.

### 4. Run with Docker

From the repository root:

```bash
docker-compose up -d
```

- API: http://localhost:5000  
- Client: http://localhost:3000  
- SQL Server: localhost:1433 (login `sa`, password `TaskManager_Pass123`)

---

## Solution Structure

```
Task Manager/
├── src/
│   ├── TaskManager.Domain/       # Entities and enums
│   ├── TaskManager.Application/ # DTOs, interfaces, application services
│   ├── TaskManager.Infrastructure/ # EF, Identity, repositories, JWT
│   └── TaskManager.WebApi/       # Controllers, SignalR, Program.cs
├── client/                        # Next.js 14 (TypeScript, Tailwind)
├── postman/                      # Postman collection for API
├── .docs/                        # Project documentation
├── Dockerfile
├── docker-compose.yml
└── README.md
```

---

## Environment and Configuration

**Backend** (`src/TaskManager.WebApi/appsettings*.json`):

- `ConnectionStrings:DefaultConnection` — SQL Server connection string (see below)  
- `Jwt:Key` — secret (at least 32 characters), `Jwt:Issuer`, `Jwt:Audience`, `Jwt:DurationInMinutes`

**Database (Development):** The default in `appsettings.Development.json` uses **LocalDB** (`(localdb)\mssqllocaldb`), which is installed with Visual Studio or Rider on Windows and does not require a separate SQL Server. If you use full SQL Server or SQL Express, set for example:
- Full SQL Server (default instance): `Server=localhost;Database=TaskManager;Trusted_Connection=True;MultipleActiveResultSets=true`
- SQL Express: `Server=.\SQLEXPRESS;Database=TaskManager;Trusted_Connection=True;MultipleActiveResultSets=true`
- Docker (from `docker-compose`): `Server=localhost,1433;Database=TaskManager;User Id=sa;Password=TaskManager_Pass123;TrustServerCertificate=True`

**Frontend** (`client/.env.local`):

- `NEXT_PUBLIC_API_URL` — API URL  
- `NEXT_PUBLIC_SIGNALR_URL` — SignalR hub URL  

---

## Additional

- **Postman:** import the collection `postman/Task Manager API.json` (after login, set the token in the `token` variable).  
- **Security:** do not store the JWT key or passwords in the repo; configure CORS and consider rate limiting for production.
