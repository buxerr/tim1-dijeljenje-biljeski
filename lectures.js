// Ulazna točka stranice predavanja: ovdje se odabiru konkretne implementacije i povezuju u kontroler.
import { createLectureController } from './lecture-controller.js';
import { createCourseCatalog } from './lecture-course-catalog.js';
import { createLectureFormView } from './lecture-form-view.js';
import { createLectureListView } from './lecture-list-view.js';
import { createLectureRepository } from './lecture-repository.js';
import { createStorageListStore } from './lecture-storage.js';
import { createLectureValidator } from './lecture-validation.js';

// Dogovoreni ključevi i strukture (usklađeno s courses.js):
// biljeske.courses:  [{ id, name }]
// biljeske.lectures: [{ id, name, courseId }]
const COURSES_KEY = 'biljeske.courses';
const LECTURES_KEY = 'biljeske.lectures';

const browserStorage = () => window.localStorage;

const controller = createLectureController({
  courses: createCourseCatalog(createStorageListStore(browserStorage, COURSES_KEY)),
  lectures: createLectureRepository(createStorageListStore(browserStorage, LECTURES_KEY)),
  validator: createLectureValidator(),
  form: createLectureFormView(document),
  list: createLectureListView(document),
});

controller.start();
