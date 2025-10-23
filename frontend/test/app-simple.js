// Simple Freelance Music App
console.log('Freelance Music App loaded');

// Application state
let currentView = 'login';
let currentUser = null;
let selectedUserType = null;

// Initialize the application
document.addEventListener('DOMContentLoaded', function() {
  console.log('Freelance Music App initialized');
  showLoginPage();
});

// Login functions
function showLoginPage() {
  currentView = 'login';
  const app = document.getElementById('app');
  app.innerHTML = `
    <div class="login-container">
      <div class="container">
        <div class="row justify-content-center">
          <div class="col-lg-8">
            <div class="login-card p-5">
              <div class="text-center mb-5">
                <h1 class="display-4 text-pink fw-bold">🎵 Freelance Music</h1>
                <p class="lead text-muted">Welcome to the Music Lessons Platform</p>
              </div>
              
              <div class="row mb-4">
                <div class="col-md-4 mb-3">
                  <div class="user-type-card" onclick="selectUserType('student')" id="studentCard">
                    <div class="user-icon">🎓</div>
                    <h4 class="text-pink">Student</h4>
                    <p class="text-muted">Book lessons and learn music</p>
                  </div>
                </div>
                <div class="col-md-4 mb-3">
                  <div class="user-type-card" onclick="selectUserType('teacher')" id="teacherCard">
                    <div class="user-icon">👨‍🏫</div>
                    <h4 class="text-pink">Teacher</h4>
                    <p class="text-muted">Teach and share your expertise</p>
                  </div>
                </div>
                <div class="col-md-4 mb-3">
                  <div class="user-type-card" onclick="selectUserType('admin')" id="adminCard">
                    <div class="user-icon">👑</div>
                    <h4 class="text-pink">Admin</h4>
                    <p class="text-muted">Manage and view reports</p>
                  </div>
                </div>
              </div>
              
              <div id="loginForm" style="display: none;">
                <form id="userLoginForm">
                  <div class="mb-4">
                    <label for="userEmail" class="form-label fw-bold text-pink">Email Address</label>
                    <input type="email" class="form-control" id="userEmail" placeholder="Enter your email" required>
                  </div>
                  <div class="mb-4">
                    <label for="userPassword" class="form-label fw-bold text-pink">Password</label>
                    <input type="password" class="form-control" id="userPassword" placeholder="Enter your password" required>
                  </div>
                  <div class="d-grid gap-2 mb-3">
                    <button type="submit" class="btn btn-pink btn-lg">
                      Login as <span id="loginUserType"></span>
                    </button>
                  </div>
                  <div class="text-center">
                    <button type="button" class="btn btn-outline-pink" onclick="showRegistration()">
                      New User? Register Here
                    </button>
                  </div>
                </form>
              </div>
              
              <div class="text-center mt-4">
                <button class="btn btn-outline-pink" onclick="showHomePage()">
                  Continue as Guest
                </button>
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  `;
}

function selectUserType(userType) {
  selectedUserType = userType;
  
  // Remove selected class from all cards
  document.querySelectorAll('.user-type-card').forEach(card => {
    card.classList.remove('selected');
  });
  
  // Add selected class to clicked card
  document.getElementById(userType + 'Card').classList.add('selected');
  
  // Show login form
  document.getElementById('loginForm').style.display = 'block';
  document.getElementById('loginUserType').textContent = userType.charAt(0).toUpperCase() + userType.slice(1);
  
  // Add form event listener
  setTimeout(() => {
    document.getElementById('userLoginForm').addEventListener('submit', handleLogin);
  }, 100);
}

function handleLogin(e) {
  e.preventDefault();
  
  const email = document.getElementById('userEmail').value;
  const password = document.getElementById('userPassword').value;
  
  if (email && password) {
    currentUser = {
      name: email.split('@')[0],
      email: email,
      type: selectedUserType,
      id: Math.floor(Math.random() * 1000)
    };
    
    alert(`Welcome back, ${currentUser.name}!`);
    showHomePage();
  } else {
    alert('Please fill in all fields');
  }
}

function showRegistration() {
  const app = document.getElementById('app');
  app.innerHTML = `
    <div class="login-container">
      <div class="container">
        <div class="row justify-content-center">
          <div class="col-lg-6">
            <div class="login-card p-5">
              <div class="text-center mb-4">
                <h2 class="text-pink fw-bold">Create Account</h2>
                <p class="text-muted">Join our music community</p>
              </div>
              
              <div class="row mb-4">
                <div class="col-md-4 mb-3">
                  <div class="user-type-card" onclick="selectRegistrationType('student')" id="regStudentCard">
                    <div class="user-icon">🎓</div>
                    <h5 class="text-pink">Student</h5>
                  </div>
                </div>
                <div class="col-md-4 mb-3">
                  <div class="user-type-card" onclick="selectRegistrationType('teacher')" id="regTeacherCard">
                    <div class="user-icon">👨‍🏫</div>
                    <h5 class="text-pink">Teacher</h5>
                  </div>
                </div>
                <div class="col-md-4 mb-3">
                  <div class="user-type-card" onclick="selectRegistrationType('admin')" id="regAdminCard">
                    <div class="user-icon">👑</div>
                    <h5 class="text-pink">Admin</h5>
                  </div>
                </div>
              </div>
              
              <div id="registrationForm" style="display: none;">
                <form id="userRegistrationForm">
                  <div class="mb-3">
                    <label for="regName" class="form-label fw-bold text-pink">Full Name</label>
                    <input type="text" class="form-control" id="regName" placeholder="Enter your full name" required>
                  </div>
                  <div class="mb-3">
                    <label for="regEmail" class="form-label fw-bold text-pink">Email Address</label>
                    <input type="email" class="form-control" id="regEmail" placeholder="Enter your email" required>
                  </div>
                  <div class="mb-3">
                    <label for="regPassword" class="form-label fw-bold text-pink">Password</label>
                    <input type="password" class="form-control" id="regPassword" placeholder="Create a password" required>
                  </div>
                  <div class="mb-3">
                    <label for="regInstrument" class="form-label fw-bold text-pink">Instrument</label>
                    <input type="text" class="form-control" id="regInstrument" placeholder="e.g., Piano, Guitar, Violin" required>
                  </div>
                  <div class="mb-3">
                    <label for="regContact" class="form-label fw-bold text-pink">Contact Information</label>
                    <input type="text" class="form-control" id="regContact" placeholder="Phone number or email" required>
                  </div>
                  <div class="d-grid gap-2 mb-3">
                    <button type="submit" class="btn btn-pink btn-lg">
                      Register as <span id="regUserType"></span>
                    </button>
                  </div>
                </form>
              </div>
              
              <div class="text-center">
                <button class="btn btn-outline-pink" onclick="showLoginPage()">
                  Back to Login
                </button>
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  `;
}

function selectRegistrationType(userType) {
  selectedUserType = userType;
  
  // Remove selected class from all cards
  document.querySelectorAll('.user-type-card').forEach(card => {
    card.classList.remove('selected');
  });
  
  // Add selected class to clicked card
  document.getElementById('reg' + userType.charAt(0).toUpperCase() + userType.slice(1) + 'Card').classList.add('selected');
  
  // Show registration form
  document.getElementById('registrationForm').style.display = 'block';
  document.getElementById('regUserType').textContent = userType.charAt(0).toUpperCase() + userType.slice(1);
  
  // Add form event listener
  setTimeout(() => {
    document.getElementById('userRegistrationForm').addEventListener('submit', handleRegistration);
  }, 100);
}

function handleRegistration(e) {
  e.preventDefault();
  
  const name = document.getElementById('regName').value;
  const email = document.getElementById('regEmail').value;
  const password = document.getElementById('regPassword').value;
  const instrument = document.getElementById('regInstrument').value;
  const contact = document.getElementById('regContact').value;
  
  if (name && email && password && instrument && contact) {
    currentUser = {
      name: name,
      email: email,
      type: selectedUserType,
      instrument: instrument,
      contact: contact,
      id: Math.floor(Math.random() * 1000)
    };
    
    alert(`Welcome to Freelance Music, ${name}! Your ${selectedUserType} account has been created.`);
    showHomePage();
  } else {
    alert('Please fill in all fields');
  }
}

function showHomePage() {
  currentView = 'home';
  const app = document.getElementById('app');
  app.innerHTML = `
    <nav class="navbar navbar-expand-lg navbar-dark navbar-pink">
      <div class="container">
        <a class="navbar-brand fw-bold" href="#" onclick="showHomePage()">🎵 Freelance Music</a>
        <div class="navbar-nav">
          <a class="nav-link" href="#" onclick="showHomePage()">Home</a>
          <a class="nav-link" href="#" onclick="showTeachers()">Teachers</a>
          <a class="nav-link" href="#" onclick="showStudents()">Students</a>
          <a class="nav-link" href="#" onclick="showLessons()">Lessons</a>
          <a class="nav-link" href="#" onclick="showAdminReports()">Admin Reports</a>
          ${currentUser ? `
            <a class="nav-link" href="#" onclick="logout()">Logout</a>
          ` : `
            <a class="nav-link" href="#" onclick="showLoginPage()">Login</a>
          `}
        </div>
      </div>
    </nav>
    
    <div class="container mt-4">
      <div class="row">
        <div class="col-12">
          <div class="card card-pink p-5">
            <div class="text-center mb-4">
              <h1 class="display-4 text-pink fw-bold">🎵 Welcome to Freelance Music</h1>
              <p class="lead text-muted">Connect with music teachers and book lessons online</p>
            </div>
            <hr class="my-4">
            <p class="text-center">Whether you're a teacher looking to share your expertise or a student eager to learn, our platform makes music education accessible to everyone.</p>
            <div class="row mt-4">
              <div class="col-md-6 mb-3">
                <div class="card card-pink">
                  <div class="card-body text-center">
                    <div class="user-icon">👨‍🏫</div>
                    <h5 class="card-title text-pink">For Teachers</h5>
                    <p class="card-text">Create your profile, set your rates, and start teaching students.</p>
                    <button class="btn btn-pink" onclick="showTeacherRegistration()">Register as Teacher</button>
                  </div>
                </div>
              </div>
              <div class="col-md-6 mb-3">
                <div class="card card-pink">
                  <div class="card-body text-center">
                    <div class="user-icon">🎓</div>
                    <h5 class="card-title text-pink">For Students</h5>
                    <p class="card-text">Find teachers, book lessons, and start your musical journey.</p>
                    <button class="btn btn-pink" onclick="showStudentRegistration()">Register as Student</button>
                  </div>
                </div>
              </div>
            </div>
            ${!currentUser ? `
              <div class="text-center mt-4">
                <p class="text-muted">Already have an account?</p>
                <button class="btn btn-outline-pink" onclick="showLoginPage()">Login Here</button>
              </div>
            ` : `
              <div class="text-center mt-4">
                <p class="text-pink fw-bold">Welcome back, ${currentUser.name}!</p>
                <button class="btn btn-outline-pink" onclick="showUserProfile()">View Profile</button>
              </div>
            `}
          </div>
        </div>
      </div>
    </div>
  `;
}

function logout() {
  currentUser = null;
  selectedUserType = null;
  alert('You have been logged out');
  showHomePage();
}

function showUserProfile() {
  if (!currentUser) return;
  
  const app = document.getElementById('app');
  app.innerHTML = `
    <nav class="navbar navbar-expand-lg navbar-dark navbar-pink">
      <div class="container">
        <a class="navbar-brand fw-bold" href="#" onclick="showHomePage()">🎵 Freelance Music</a>
        <div class="navbar-nav">
          <a class="nav-link" href="#" onclick="showHomePage()">Back to Home</a>
        </div>
      </div>
    </nav>
    
    <div class="container mt-4">
      <div class="row justify-content-center">
        <div class="col-lg-8">
          <div class="card card-pink">
            <div class="card-header bg-pink-light">
              <h3 class="text-pink mb-0">👤 User Profile</h3>
            </div>
            <div class="card-body">
              <div class="row">
                <div class="col-md-6">
                  <h5 class="text-pink">Personal Information</h5>
                  <p><strong>Name:</strong> ${currentUser.name}</p>
                  <p><strong>Email:</strong> ${currentUser.email}</p>
                  <p><strong>Type:</strong> ${currentUser.type.charAt(0).toUpperCase() + currentUser.type.slice(1)}</p>
                  <p><strong>User ID:</strong> ${currentUser.id}</p>
                </div>
                <div class="col-md-6">
                  <h5 class="text-pink">Quick Actions</h5>
                  <div class="d-grid gap-2">
                    <button class="btn btn-pink" onclick="showHomePage()">Back to Home</button>
                    <button class="btn btn-outline-pink" onclick="logout()">Logout</button>
                  </div>
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  `;
}

// Placeholder functions for other features
function showTeachers() {
  alert('Teachers page - Coming soon!');
}

function showStudents() {
  alert('Students page - Coming soon!');
}

function showLessons() {
  alert('Lessons page - Coming soon!');
}

function showAdminReports() {
  alert('Admin Reports page - Coming soon!');
}

function showTeacherRegistration() {
  alert('Teacher Registration - Coming soon!');
}

function showStudentRegistration() {
  alert('Student Registration - Coming soon!');
}
