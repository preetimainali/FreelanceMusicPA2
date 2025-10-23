# Freelance Music Platform

A full-stack web application for connecting music teachers with students, allowing lesson booking and management.

## Project Structure

```
PA2/
├── frontend/
│   ├── index.html          # Main HTML file with Bootstrap
│   └── app.js             # JavaScript application logic
├── backend/
│   └── FreelanceMusic.API/ # .NET 8.0 Web API project
│       ├── Controllers/   # API controllers
│       ├── Models/        # Data models
│       ├── Services/      # Database service
│       └── Program.cs    # Application startup
├── api/
│   └── database.db        # SQLite database
└── README.md             # This file
```

## Technology Stack

- **Frontend**: HTML5, CSS3, JavaScript (ES6+), Bootstrap 5.3.0
- **Backend**: .NET 8.0 Web API, C#
- **Database**: SQLite with Microsoft.Data.Sqlite
- **Architecture**: RESTful API with direct SQL queries

## Features

### Teacher Features
- Create teacher profiles with bio, rates, and contact information
- View and manage lesson schedules
- Set custom rates for specific students

### Student Features
- Register as a student
- Browse available teachers
- Book lessons (in-person or virtual)
- Upload sheet music for lessons

### Admin Features
- Revenue reports by quarter
- Popular instruments analysis
- Lessons booked tracking
- User statistics (students and teachers)
- Repeat lesson percentage
- Revenue distribution by instrument and student

## API Endpoints

### Teachers
- `POST /api/teachers` - Create teacher profile
- `GET /api/teachers` - List all teachers
- `GET /api/teachers/{id}` - Get teacher by ID

### Students
- `POST /api/students` - Create student profile
- `GET /api/students` - List all students
- `GET /api/students/{id}` - Get student by ID

### Lessons
- `POST /api/lessons` - Book a lesson
- `GET /api/lessons` - List all lessons
- `GET /api/lessons/teacher/{id}` - Lessons by teacher
- `GET /api/lessons/student/{id}` - Lessons by student

### Payments
- `POST /api/payments` - Verify student card
- `GET /api/payments/student/{id}` - Payment info for student

### Reports
- `GET /api/reports/revenue` - Revenue per quarter
- `GET /api/reports/popular-instruments` - Popular instruments
- `GET /api/reports/lessons-booked` - Lessons booked table
- `GET /api/reports/repeat-lessons` - Repeat lesson percentage
- `GET /api/reports/revenue-by-instrument` - Revenue by instrument
- `GET /api/reports/revenue-by-student` - Revenue by student
- `GET /api/reports/users-joined` - Total users

## Database Schema

### Teachers Table
- Id (Primary Key)
- Name
- Instrument
- Bio
- Contact
- Rate
- CustomRate

### Students Table
- Id (Primary Key)
- Name
- Instrument
- Contact

### Lessons Table
- Id (Primary Key)
- TeacherId (Foreign Key)
- StudentId (Foreign Key, nullable)
- Instrument
- DateTime
- Type (in-person/virtual)
- SheetMusicPath

### Bookings Table
- Id (Primary Key)
- LessonId (Foreign Key)
- StudentId (Foreign Key)
- TeacherId (Foreign Key)
- DateTime

### Payments Table
- Id (Primary Key)
- StudentId (Foreign Key)
- CardNumber
- ExpirationDate
- IsValid

## Getting Started

### Prerequisites
- .NET 8.0 SDK
- Modern web browser

### Running the Application

1. **Start the Backend API:**
   ```bash
   cd backend/FreelanceMusic.API
   dotnet run
   ```
   The API will be available at `https://localhost:7000`

2. **Open the Frontend:**
   - Open `frontend/index.html` in a web browser
   - Or serve it using a local web server

### Development Notes

- The database is automatically created and initialized when the API starts
- CORS is configured to allow frontend access
- All API endpoints return JSON responses
- Error handling is implemented throughout the application

## Usage

1. **For Teachers:**
   - Register as a teacher with your information and rates
   - View your profile and manage availability
   - See booked lessons

2. **For Students:**
   - Register as a student
   - Browse available teachers
   - Book lessons with preferred teachers
   - Choose between in-person and virtual lessons

3. **For Admins:**
   - Access comprehensive reports
   - Monitor revenue and user statistics
   - Track lesson bookings and popular instruments

## Features Implemented

✅ Project skeleton with proper folder structure
✅ SQLite database with all required tables
✅ .NET 8.0 Web API with RESTful endpoints
✅ Frontend with Bootstrap styling
✅ Teacher registration and management
✅ Student registration and management
✅ Lesson booking system
✅ Payment verification system
✅ Admin reporting dashboard
✅ Responsive design
✅ Error handling and validation

## Future Enhancements

- User authentication and authorization
- File upload for sheet music
- Email notifications
- Calendar integration
- Payment processing integration
- Mobile app development
