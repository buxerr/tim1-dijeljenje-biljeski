// Mjesto koje povezuje konkretne dijelove modula predmeta.
import { createCoursesController } from './courses-controller.js';
import { createCourseRepository, createLectureReader } from './course-repository.js';
import { createCourseValidator } from './course-validation.js';
import { createDefaultIdGenerator } from './course-id.js';
import { createCoursesView } from './courses-view.js';

const storage = window.localStorage;

const controller = createCoursesController({
  view: createCoursesView(),
  courses: createCourseRepository(storage, createDefaultIdGenerator()),
  lectures: createLectureReader(storage),
  validator: createCourseValidator(),
});

controller.initialize();
