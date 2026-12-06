import { createProfileController } from './profile-controller.js';
import { createProfileRepository } from './profile-repository.js';
import { createProfileValidator } from './profile-validation.js';
import { createProfileView } from './profile-view.js';

const view = createProfileView();
const repository = createProfileRepository(window.localStorage);
const validator = createProfileValidator();

const controller = createProfileController({ view, repository, validator });
controller.initialize();
