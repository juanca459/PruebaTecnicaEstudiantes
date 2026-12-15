export type StudentProfile = {
  id: number;
  firstName: string;
  lastName: string;
  email: string;
};

export type Course = {
  id: number;
  code: string;
  name: string;
  credits: number;
  professorId: number;
  professorName: string;
};

export type Enrollment = {
  courses: Course[];
  totalCredits: number;
};

export type StudentRecord = {
  fullName: string;
  courses: string[];
};

export type Page<T> = {
  items: T[];
  page: number;
  pageSize: number;
  totalPages: number;
  totalItems: number;
};

export type Classmate = { fullName: string };

export type AuthResponse = {
  accessToken: string;
  expiresAtUtc: string;
  student: StudentProfile;
};
