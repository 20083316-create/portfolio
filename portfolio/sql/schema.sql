using Microsoft.AspNetCore.Http.HttpResults;

--schema.sql : the portfolio database
-- Run this first. It removes any existing portfolio schema and rebuilds it empty.
DROP SCHEMA IF EXISTS portfolio CASCADE;
CREATE SCHEMA portfolio;

--A course I have taken.
CREATE TABLE portfolio.course (
  course_id    BIGINT        GENERATED ALWAYS AS IDENTITY,
  course_code  VARCHAR(12)   NOT NULL,
  title        VARCHAR(100)  NOT NULL,
  school_year  VARCHAR(9)    NOT NULL,
  semester     SMALLINT      NOT NULL,
  description  TEXT,
  CONSTRAINT pk_course PRIMARY KEY (course_id),
  CONSTRAINT uq_course_code UNIQUE (course_code),
  CONSTRAINT chk_course_semester CHECK (semester BETWEEN 1 AND 3)
);

--A project I made in a course. A course may have none, and a project must belong to one course.
-- ON DELETE RESTRICT: the database refuses to delete a course that still has projects.
CREATE TABLE portfolio.project (
  project_id   BIGINT        GENERATED ALWAYS AS IDENTITY,
  course_id    BIGINT        NOT NULL,
  title        VARCHAR(100)  NOT NULL,
  summary      TEXT,
  started_on   DATE          NOT NULL DEFAULT CURRENT_DATE,
  finished_on  DATE,
  video_url    VARCHAR(200),
  repo_url     VARCHAR(200),
  CONSTRAINT pk_project PRIMARY KEY (project_id),
  CONSTRAINT fk_project_course FOREIGN KEY (course_id)
      REFERENCES portfolio.course (course_id) ON DELETE RESTRICT,
  CONSTRAINT uq_project_course_title UNIQUE (course_id, title),
  CONSTRAINT chk_project_dates CHECK (finished_on IS NULL OR finished_on >= started_on)
);

--A picture of a project. A project may have none or many, and an image must belong to one project.
-- ON DELETE CASCADE: deleting a project deletes its images with it.
CREATE TABLE portfolio.project_image (
  image_id    BIGINT        GENERATED ALWAYS AS IDENTITY,
  project_id  BIGINT        NOT NULL,
  image_url   VARCHAR(300)  NOT NULL,
  sort_order  INTEGER       NOT NULL DEFAULT 1,
  CONSTRAINT pk_project_image PRIMARY KEY (image_id),
  CONSTRAINT fk_image_project FOREIGN KEY (project_id)
      REFERENCES portfolio.project (project_id) ON DELETE CASCADE,
  CONSTRAINT uq_image_project_url UNIQUE (project_id, image_url),
  CONSTRAINT chk_image_sort_order CHECK (sort_order >= 1)
);