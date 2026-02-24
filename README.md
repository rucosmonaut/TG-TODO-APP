# 📋 Todo App — Microservice task management app with Telegram notifications

![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-10.0-512BD4)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-17-336791)
![RabbitMQ](https://img.shields.io/badge/RabbitMQ-4.0-FF6600)
![Telegram Bot](https://img.shields.io/badge/Telegram_Bot-22.9-26A5E4)
![Docker](https://img.shields.io/badge/Docker-2496ED?logo=docker)

## 📋 About the project

**Todo App** is a learning microservice project for managing tasks with Telegram bot integration for notifications. The project demonstrates modern approaches to development: microservice architecture, Vertical Slice, CQRS, Message Bus, JWT authorization, and containerization.

### ✨ Functionality

#### ✅ Todo API (Microservice 1)
- User registration and JWT authorization
- CRUD operations with tasks
- Connecting a Telegram account to a user
- Publishing events in RabbitMQ

#### ✅ Notification Worker (Microservice 2)
- Receiving events from RabbitMQ
- Sending notifications to Telegram
- Storing user connections

#### ✅ Telegram Bot
- Greeting and help
- Notifications about creating/modifying/deleting tasks
- Inline buttons for quick actions
- Checking the connection status

---

## 🚀 Quick Start

### 📋 Prerequisites

- [.NET 10.0 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- [Git](https://git-scm.com/)

### 🔧 Step-by-step installation

#### 1. Cloning the repository
```bash
git clone https://github.com/rucosmonaut/TG-TODO-APP
cd todo-app
```

#### 2. Setting up environment variables
Edit the .env file in the project root

#### 3. Getting Telegram Bot Token
1. Write [@BotFather](https://t.me/botfather) in Telegram
2. Send the command /newbot
3. Enter the bot name (for example, My Todo Bot)
4. Enter the bot username (it must end with bot, for example, mytodobot)
5. Copy the received token and paste it into TELEGRAM_BOT_TOKEN in the .env file

#### 4. Running the project

```powershell
docker-compose up
```

