# TASK-007: Authentication & Authorization System - Technical Architecture Document

## 1. Architecture Design

```mermaid
graph TD
  A[User Browser] --> B[Next.js Frontend Application]
  B --> C[Auth Middleware]
  C --> D[Protected Routes]
  B --> E[Auth Context Provider]
  E --> F[Zustand Auth Store]
  F --> G[SWR Auth Hooks]
  G --> H[API Client with JWT]
  H --> I[Backend Auth API]
  I --> J[Supabase Auth Service]
  I --> K[JWT Token Management]
  
  subgraph "Frontend Layer"
    B
    C
    D
    E
  end
  
  subgraph "State Management"
    F
    G
  end
  
  subgraph "Backend Layer"
    I
    K
  end
  
  subgraph "Authentication Service"
    J
  end
```

## 2. Technology Description

* **Frontend**: React\@19 + Next.js\@15 + TypeScript\@5 + Tailwind CSS\@4

* **Authentication**: Supabase Auth + JWT tokens + httpOnly cookies

* **State Management**: Zustand + SWR for auth state and API calls

* **Form Validation**: Zod + React Hook Form

* **Security**: Next.js middleware + CSRF protection + rate limiting

## 3. Route Definitions

| Route              | Purpose                      | Protection Level                         |
| ------------------ | ---------------------------- | ---------------------------------------- |
| /login             | User authentication page     | Public only (redirects if authenticated) |
| /register          | User registration page       | Public only (redirects if authenticated) |
| /forgot-password   | Password reset request       | Public only                              |
| /reset-password    | Password reset with token    | Public with token validation             |
| /verify-email      | Email verification           | Public with token validation             |
| /dashboard         | Main user dashboard          | Protected (authenticated users)          |
| /profile           | User profile management      | Protected (authenticated users)          |
| /settings/security | Security settings and 2FA    | Protected (authenticated users)          |
| /admin             | Admin dashboard              | Protected (admin role only)              |
| /admin/users       | User management              | Protected (admin role only)              |
| /api/auth/\*       | Authentication API endpoints | Public with rate limiting                |

## 4. API Definitions

### 4.1 Core Authentication API

**User Registration**

```
POST /api/auth/register
```

Request:

| Param Name      | Param Type | isRequired | Description                     |
| --------------- | ---------- | ---------- | ------------------------------- |
| email           | string     | true       | User email address              |
| password        | string     | true       | User password (min 8 chars)     |
| confirmPassword | string     | true       | Password confirmation           |
| role            | string     | true       | User role (viewer, trader)      |
| acceptTerms     | boolean    | true       | Terms and conditions acceptance |

Response:

| Param Name | Param Type | Description              |
| ---------- | ---------- | ------------------------ |
| success    | boolean    | Registration status      |
| message    | string     | Success or error message |
| userId     | string     | Created user ID          |

Example:

```json
{
  "email": "user@example.com",
  "password": "SecurePass123!",
  "confirmPassword": "SecurePass123!",
  "role": "trader",
  "acceptTerms": true
}
```

**User Login**

```
POST /api/auth/login
```

Request:

| Param Name    | Param Type | isRequired | Description               |
| ------------- | ---------- | ---------- | ------------------------- |
| email         | string     | true       | User email address        |
| password      | string     | true       | User password             |
| rememberMe    | boolean    | false      | Extended session duration |
| twoFactorCode | string     | false      | 2FA verification code     |

Response:

| Param Name   | Param Type | Description           |
| ------------ | ---------- | --------------------- |
| success      | boolean    | Login status          |
| user         | object     | User profile data     |
| accessToken  | string     | JWT access token      |
| refreshToken | string     | JWT refresh token     |
| expiresIn    | number     | Token expiration time |

**Token Refresh**

```
POST /api/auth/refresh
```

Request:

| Param Name   | Param Type | isRequired | Description         |
| ------------ | ---------- | ---------- | ------------------- |
| refreshToken | string     | true       | Valid refresh token |

Response:

| Param Name  | Param Type | Description           |
| ----------- | ---------- | --------------------- |
| accessToken | string     | New JWT access token  |
| expiresIn   | number     | Token expiration time |

**Password Reset Request**

```
POST /api/auth/forgot-password
```

Request:

| Param Name | Param Type | isRequired | Description        |
| ---------- | ---------- | ---------- | ------------------ |
| email      | string     | true       | User email address |

Response:

| Param Name | Param Type | Description          |
| ---------- | ---------- | -------------------- |
| success    | boolean    | Request status       |
| message    | string     | Confirmation message |

**Password Reset**

```
POST /api/auth/reset-password
```

Request:

| Param Name      | Param Type | isRequired | Description           |
| --------------- | ---------- | ---------- | --------------------- |
| token           | string     | true       | Password reset token  |
| password        | string     | true       | New password          |
| confirmPassword | string     | true       | Password confirmation |

**Two-Factor Authentication Setup**

```
POST /api/auth/2fa/setup
```

Response:

| Param Name  | Param Type | Description           |
| ----------- | ---------- | --------------------- |
| qrCode      | string     | Base64 QR code image  |
| secret      | string     | 2FA secret key        |
| backupCodes | string\[]  | Recovery backup codes |

**Two-Factor Authentication Verify**

```
POST /api/auth/2fa/verify
```

Request:

| Param Name | Param Type | isRequired | Description               |
| ---------- | ---------- | ---------- | ------------------------- |
| code       | string     | true       | 6-digit verification code |

## 5. Server Architecture Diagram

```mermaid
graph TD
  A[Client Request] --> B[Next.js Middleware]
  B --> C[Route Protection Check]
  C --> D[JWT Token Validation]
  D --> E[Role-Based Access Control]
  E --> F[API Route Handler]
  F --> G[Auth Service Layer]
  G --> H[Supabase Auth Client]
  G --> I[Token Management]
  I --> J[Database Operations]
  
  subgraph "Middleware Layer"
    B
    C
    D
    E
  end
  
  subgraph "API Layer"
    F
    G
  end
  
  subgraph "Service Layer"
    H
    I
    J
  end
```

## 6. Data Model

### 6.1 Data Model Definition

```mermaid
erDiagram
  USER ||--o{ USER_SESSION : has
  USER ||--o{ USER_ROLE : assigned
  USER ||--o{ TWO_FACTOR_AUTH : configures
  USER ||--o{ PASSWORD_RESET : requests
  USER ||--o{ EMAIL_VERIFICATION : requires
  
  USER {
    uuid id PK
    string email UK
    string password_hash
    string first_name
    string last_name
    string avatar_url
    enum role
    boolean email_verified
    boolean two_factor_enabled
    timestamp created_at
    timestamp updated_at
    timestamp last_login
  }
  
  USER_SESSION {
    uuid id PK
    uuid user_id FK
    string refresh_token
    string device_info
    string ip_address
    timestamp expires_at
    timestamp created_at
  }
  
  USER_ROLE {
    uuid id PK
    uuid user_id FK
    enum role_name
    json permissions
    timestamp assigned_at
    uuid assigned_by FK
  }
  
  TWO_FACTOR_AUTH {
    uuid id PK
    uuid user_id FK
    string secret_key
    json backup_codes
    boolean enabled
    timestamp created_at
    timestamp last_used
  }
  
  PASSWORD_RESET {
    uuid id PK
    uuid user_id FK
    string reset_token
    timestamp expires_at
    boolean used
    timestamp created_at
  }
  
  EMAIL_VERIFICATION {
    uuid id PK
    uuid user_id FK
    string verification_token
    timestamp expires_at
    boolean verified
    timestamp created_at
  }
```

### 6.2 Data Definition Language

**Users Table**

```sql
-- Create users table
CREATE TABLE users (
  id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  email VARCHAR(255) UNIQUE NOT NULL,
  password_hash VARCHAR(255) NOT NULL,
  first_name VARCHAR(100),
  last_name VARCHAR(100),
  avatar_url TEXT,
  role VARCHAR(20) DEFAULT 'viewer' CHECK (role IN ('viewer', 'trader', 'admin')),
  email_verified BOOLEAN DEFAULT FALSE,
  two_factor_enabled BOOLEAN DEFAULT FALSE,
  created_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
  updated_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
  last_login TIMESTAMP WITH TIME ZONE
);

-- Create indexes
CREATE INDEX idx_users_email ON users(email);
CREATE INDEX idx_users_role ON users(role);
CREATE INDEX idx_users_created_at ON users(created_at DESC);

-- Enable RLS
ALTER TABLE users ENABLE ROW LEVEL SECURITY;

-- RLS Policies
CREATE POLICY "Users can view own profile" ON users
  FOR SELECT USING (auth.uid() = id);

CREATE POLICY "Users can update own profile" ON users
  FOR UPDATE USING (auth.uid() = id);

-- Grant permissions
GRANT SELECT, UPDATE ON users TO authenticated;
GRANT SELECT ON users TO anon;
```

**User Sessions Table**

```sql
-- Create user_sessions table
CREATE TABLE user_sessions (
  id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  user_id UUID NOT NULL REFERENCES users(id) ON DELETE CASCADE,
  refresh_token VARCHAR(255) UNIQUE NOT NULL,
  device_info JSONB,
  ip_address INET,
  expires_at TIMESTAMP WITH TIME ZONE NOT NULL,
  created_at TIMESTAMP WITH TIME ZONE DEFAULT NOW()
);

-- Create indexes
CREATE INDEX idx_user_sessions_user_id ON user_sessions(user_id);
CREATE INDEX idx_user_sessions_refresh_token ON user_sessions(refresh_token);
CREATE INDEX idx_user_sessions_expires_at ON user_sessions(expires_at);

-- Enable RLS
ALTER TABLE user_sessions ENABLE ROW LEVEL SECURITY;

-- RLS Policies
CREATE POLICY "Users can view own sessions" ON user_sessions
  FOR SELECT USING (user_id = auth.uid());

CREATE POLICY "Users can delete own sessions" ON user_sessions
  FOR DELETE USING (user_id = auth.uid());

-- Grant permissions
GRANT SELECT, DELETE ON user_sessions TO authenticated;
```

**Two-Factor Authentication Table**

```sql
-- Create two_factor_auth table
CREATE TABLE two_factor_auth (
  id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  user_id UUID NOT NULL REFERENCES users(id) ON DELETE CASCADE,
  secret_key VARCHAR(255) NOT NULL,
  backup_codes JSONB,
  enabled BOOLEAN DEFAULT FALSE,
  created_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
  last_used TIMESTAMP WITH TIME ZONE
);

-- Create indexes
CREATE UNIQUE INDEX idx_two_factor_auth_user_id ON two_factor_auth(user_id);

-- Enable RLS
ALTER TABLE two_factor_auth ENABLE ROW LEVEL SECURITY;

-- RLS Policies
CREATE POLICY "Users can manage own 2FA" ON two_factor_auth
  FOR ALL USING (user_id = auth.uid());

-- Grant permissions
GRANT ALL PRIVILEGES ON two_factor_auth TO authenticated;
```

**Password Reset Table**

```sql
-- Create password_reset table
CREATE TABLE password_reset (
  id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  user_id UUID NOT NULL REFERENCES users(id) ON DELETE CASCADE,
  reset_token VARCHAR(255) UNIQUE NOT NULL,
  expires_at TIMESTAMP WITH TIME ZONE NOT NULL,
  used BOOLEAN DEFAULT FALSE,
  created_at TIMESTAMP WITH TIME ZONE DEFAULT NOW()
);

-- Create indexes
CREATE INDEX idx_password_reset_token ON password_reset(reset_token);
CREATE INDEX idx_password_reset_expires_at ON password_reset(expires_at);

-- Auto-cleanup expired tokens
CREATE OR REPLACE FUNCTION cleanup_expired_password_resets()
RETURNS void AS $$
BEGIN
  DELETE FROM password_reset WHERE expires_at < NOW();
END;
$$ LANGUAGE plpgsql;

-- Grant permissions
GRANT SELECT, INSERT, UPDATE ON password_reset TO anon;
GRANT ALL PRIVILEGES ON password_reset TO authenticated;
```

**Initial Data**

```sql
-- Insert default admin user
INSERT INTO users (email, password_hash, first_name, last_name, role, email_verified)
VALUES (
  'admin@okxcosmos.com',
  '$2b$12$LQv3c1yqBWVHxkd0LHAkCOYz6TtxMQJqhN8/LewdBPj/RK.s5uO9G', -- hashed password
  'System',
  'Administrator',
  'admin',
  true
);

-- Insert sample trader user
INSERT INTO users (email, password_hash, first_name, last_name, role, email_verified)
VALUES (
  'trader@example.com',
  '$2b$12$LQv3c1yqBWVHxkd0LHAkCOYz6TtxMQJqhN8/LewdBPj/RK.s5uO9G',
  'John',
  'Trader',
  'trader',
  true
);
```

