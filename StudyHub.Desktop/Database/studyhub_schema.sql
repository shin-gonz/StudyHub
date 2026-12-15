CREATE DATABASE IF NOT EXISTS studyhub_db;
USE studyhub_db;

CREATE TABLE IF NOT EXISTS users (
    user_id INT AUTO_INCREMENT PRIMARY KEY,
    full_name VARCHAR(100) NOT NULL,
    email VARCHAR(100) NOT NULL UNIQUE,
    PASSWORD VARCHAR(255) NOT NULL,
    ROLE ENUM('Student', 'Administrator') NOT NULL DEFAULT 'Student',
    course VARCHAR(100) NULL,
    year_level VARCHAR(50) NULL
);

CREATE TABLE IF NOT EXISTS resources (
    resource_id INT AUTO_INCREMENT PRIMARY KEY,
    student_id INT NOT NULL,
    title VARCHAR(150) NOT NULL,
    DESCRIPTION TEXT NOT NULL,
    SUBJECT VARCHAR(100) NOT NULL,
    author_name VARCHAR(100) NOT NULL,
    resource_type ENUM('PDF', 'Link') NOT NULL,
    file_path_or_url VARCHAR(255) NOT NULL,
    date_uploaded DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (student_id) REFERENCES users(user_id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS comments (
    comment_id INT AUTO_INCREMENT PRIMARY KEY,
    resource_id INT NOT NULL,
    student_id INT NOT NULL,
    content TEXT NOT NULL,
    date_posted DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (resource_id) REFERENCES resources(resource_id) ON DELETE CASCADE,
    FOREIGN KEY (student_id) REFERENCES users(user_id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS bookmarks (
    bookmark_id INT AUTO_INCREMENT PRIMARY KEY,
    student_id INT NOT NULL,
    resource_id INT NOT NULL,
    date_bookmarked DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UNIQUE KEY unique_bookmark (student_id, resource_id),
    FOREIGN KEY (student_id) REFERENCES users(user_id) ON DELETE CASCADE,
    FOREIGN KEY (resource_id) REFERENCES resources(resource_id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS recently_viewed (
    view_id INT AUTO_INCREMENT PRIMARY KEY,
    student_id INT NOT NULL,
    resource_id INT NOT NULL,
    viewed_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UNIQUE KEY unique_view (student_id, resource_id),
    FOREIGN KEY (student_id) REFERENCES users(user_id) ON DELETE CASCADE,
    FOREIGN KEY (resource_id) REFERENCES resources(resource_id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS reports (
    report_id INT AUTO_INCREMENT PRIMARY KEY,
    reporter_id INT NOT NULL,
    target_id INT NOT NULL,
    target_type ENUM('Resource', 'Comment') NOT NULL,
    target_snapshot VARCHAR(255) NULL,
    reason TEXT NOT NULL,
    STATUS ENUM('Pending', 'Resolved', 'Dismissed') NOT NULL DEFAULT 'Pending',
    date_reported DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (reporter_id) REFERENCES users(user_id) ON DELETE CASCADE
);

-- Seed Default Accounts (Passwords are automatically upgraded to PBKDF2 hashes on first login)
INSERT IGNORE INTO users (user_id, full_name, email, PASSWORD, ROLE, course, year_level) VALUES
(1, 'System Admin', 'admin@studyhub.edu', 'admin123', 'Administrator', NULL, NULL),
(2, 'Juan Dela Cruz', 'juan@student.edu', 'pass123', 'Student', 'BS Computer Science', '2nd Year');