if db_id('GASF') is null create database GASF;
go

use GASF;
go

if object_id('roles', 'U') is null
create table roles(
  id int identity(1,1) primary key,
  name nvarchar(50) unique not null
);

if object_id('users', 'U') is null
create table users(
  id int identity(1,1) primary key,
  username nvarchar(100) unique not null,
  email nvarchar(255) not null,
  password_hash nvarchar(64) not null,
  role_id int not null references roles(id),
  active bit not null default 1,
  created_at datetime2 not null
);

if object_id('students', 'U') is null
create table students(
  id int identity(1,1) primary key,
  last_name nvarchar(100) not null,
  first_name nvarchar(100) not null,
  cnp nvarchar(13) not null,
  email nvarchar(255) not null,
  study_form nvarchar(20) not null,
  study_year nvarchar(10) not null,
  active bit not null default 1,
  created_at datetime2 not null,
  updated_by int null references users(id)
);

if object_id('teachers', 'U') is null
create table teachers(
  id int identity(1,1) primary key,
  last_name nvarchar(100) not null,
  first_name nvarchar(100) not null,
  email nvarchar(255) not null,
  phone nvarchar(20) null,
  department nvarchar(100) null,
  created_at datetime2 not null,
  updated_by int null references users(id)
);

if object_id('disciplines', 'U') is null
create table disciplines(
  id int identity(1,1) primary key,
  name nvarchar(150) not null,
  credits int not null,
  hours int not null,
  semester int not null,
  created_at datetime2 not null,
  updated_by int null references users(id)
);

if object_id('grades', 'U') is null
create table grades(
  id int identity(1,1) primary key,
  student_id int not null references students(id),
  discipline_id int not null references disciplines(id),
  value int not null check(value between 1 and 10),
  semester int not null,
  created_at datetime2 not null,
  updated_by int null references users(id)
);

if object_id('documents', 'U') is null
create table documents(
  id int identity(1,1) primary key,
  user_id int not null references users(id),
  original_name nvarchar(260) not null,
  path nvarchar(500) not null,
  created_at datetime2 not null
);

if object_id('audit_logs', 'U') is null
create table audit_logs(
  id int identity(1,1) primary key,
  user_id int null references users(id),
  action nvarchar(50) not null,
  entity nvarchar(50) not null,
  details nvarchar(500) null,
  created_at datetime2 not null
);
