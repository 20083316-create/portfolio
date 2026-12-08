--seed.sql : sample data for the portfolio database
-- Run this after schema.sql. Courses, projects and images are numbered 1, 2, 3 ... in the order below.
-- Replace the titles, dates, links and image addresses with your own when you are ready.

INSERT INTO portfolio.course (course_code, title, school_year, semester, description) VALUES
  ('DBMWEB1', 'Database Management and Web Systems', '2026-2027', 1, 'SQL on Supabase, and web applications built with ASP.NET Core MVC.'),
  ('CMPTRB1', 'Computer Troubleshooting', '2026-2027', 1, 'Finding and fixing hardware and firmware problems.'),
  ('LITERA1', 'Living in the IT Era 1', '2025-2026', 1, 'How information technology serves people and communities.'),
  ('DITRUC2', 'Discrete Structures 2', '2026-2027', 1, 'Counting, relations and graphs.');

--DITRUC2 has no project on purpose: a course may have none.

INSERT INTO portfolio.project (course_id, title, summary, started_on, finished_on, video_url, repo_url) VALUES
  (1, 'Library System 1',  'Books and members with list, add, edit and delete pages, connected to Supabase.',
      '2026-10-05', '2026-10-16', 'https://www.youtube.com/watch?v=aqz-KE-bpKQ', 'https://github.com/example/library'),
  (1, 'Library System 2', 'Error messages, validation with regular expressions, and loans saved inside a transaction.',
      '2026-10-20', '2026-11-03', NULL, 'https://github.com/example/library'),
  (1, 'Midterm Notepad', 'A notepad with list, add, edit and delete pages, built on its own branch.',
      '2026-10-20', '2026-10-22', NULL, 'https://github.com/example/library'),
  (2, 'BIOS and UEFI Lab', 'Explored the BIOS setup screens of a ThinkStation in a simulator.',
      '2026-09-14', '2026-09-18', NULL, NULL),
  (3, 'Barangay Link', 'A short video about a website where residents request barangay documents online.',
      '2025-11-17', '2025-12-05', 'https://youtu.be/aqz-KE-bpKQ', NULL);

INSERT INTO portfolio.project_image(project_id, image_url, sort_order) VALUES
  (1, 'https://picsum.photos/seed/library1-list/800/450',    1),
  (1, 'https://picsum.photos/seed/library1-form/800/450', 2),
  (1, 'https://picsum.photos/seed/library1-delete/800/450', 3),
  (2, 'https://picsum.photos/seed/library2-loans/800/450', 1),
  (2, 'https://picsum.photos/seed/library2-borrow/800/450', 2),
  (3, 'https://picsum.photos/seed/notepad-list/800/450', 1),
  (4, 'https://picsum.photos/seed/bios-main/800/450', 1),
  (4, 'https://picsum.photos/seed/bios-boot/800/450', 2),
  (5, 'https://picsum.photos/seed/barangay-home/800/450', 1),
  (5, 'https://picsum.photos/seed/barangay-request/800/450', 2);

--Confirm: 4 courses, 5 projects, 10 images
SELECT (SELECT COUNT(*) FROM portfolio.course)        AS courses,
       (SELECT COUNT(*) FROM portfolio.project)       AS projects,
       (SELECT COUNT(*) FROM portfolio.project_image) AS images;