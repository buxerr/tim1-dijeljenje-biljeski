import { beforeEach, describe, expect, it, vi } from 'vitest';
import { createProfileController } from '../../../profile-controller.js';

const profile = {
  fullName: 'Niko Filipić',
  email: 'niko@student.hr',
  studyProgram: 'Programsko inženjerstvo',
};

function makeController({ loadedProfile = null, validationErrors = [], saveError = null, loadError = null } = {}) {
  const handlers = {};
  const view = {
    onSubmit: vi.fn((handler) => { handlers.submit = handler; }),
    onEdit: vi.fn((handler) => { handlers.edit = handler; }),
    readForm: vi.fn(() => profile),
    showForm: vi.fn(),
    showMessage: vi.fn(),
    showProfile: vi.fn(),
  };
  const repository = {
    load: vi.fn(async () => {
      if (loadError) throw loadError;
      return loadedProfile;
    }),
    save: vi.fn(async () => {
      if (saveError) throw saveError;
      return profile;
    }),
  };
  const validator = { validate: vi.fn(() => validationErrors) };
  const controller = createProfileController({ view, repository, validator });
  return { controller, handlers, view, repository, validator };
}

describe('createProfileController', () => {
  it('shows an existing profile during initialization', async () => {
    const { controller, view } = makeController({ loadedProfile: profile });

    controller.initialize();
    await vi.waitFor(() => expect(view.showProfile).toHaveBeenCalledWith(profile));
  });

  it('shows an empty form when there is no saved profile', async () => {
    const { controller, view } = makeController();

    controller.initialize();
    await vi.waitFor(() => expect(view.showForm).toHaveBeenCalledOnce());
  });

  it('shows the form and an explanation when loading fails', async () => {
    const { controller, view } = makeController({ loadError: new Error('offline') });

    controller.initialize();
    await vi.waitFor(() => expect(view.showMessage).toHaveBeenCalledWith(
      'Profil se ne može dohvatiti. Pokreni aplikaciju putem Docker Composea.',
    ));
    expect(view.showForm).toHaveBeenCalledOnce();
  });

  it('prevents submission and displays the first validation error', async () => {
    const { handlers, view, repository, validator } = makeController({ validationErrors: ['Nedostaje ime.'] });
    const event = { preventDefault: vi.fn() };

    await handlers.submit(event);

    expect(event.preventDefault).toHaveBeenCalledOnce();
    expect(view.readForm).toHaveBeenCalledOnce();
    expect(validator.validate).toHaveBeenCalledWith(profile);
    expect(repository.save).not.toHaveBeenCalled();
    expect(view.showMessage).toHaveBeenCalledWith('Nedostaje ime.');
  });

  it('saves a valid profile and switches to the profile view', async () => {
    const { handlers, view, repository } = makeController();

    await handlers.submit({ preventDefault: vi.fn() });

    expect(repository.save).toHaveBeenCalledWith(profile);
    expect(view.showProfile).toHaveBeenCalledWith(profile);
  });

  it('shows a message when saving fails', async () => {
    const { handlers, view } = makeController({ saveError: new Error('offline') });

    await handlers.submit({ preventDefault: vi.fn() });

    expect(view.showMessage).toHaveBeenCalledWith('Profil se nije mogao spremiti na poslužitelju.');
    expect(view.showProfile).not.toHaveBeenCalled();
  });

  it('loads the profile when edit is selected', async () => {
    const { handlers, view } = makeController({ loadedProfile: profile });

    await handlers.edit();

    expect(view.showForm).toHaveBeenCalledWith(profile);
  });

  it('shows a message when loading for edit fails', async () => {
    const { handlers, view } = makeController({ loadError: new Error('offline') });

    await handlers.edit();

    expect(view.showMessage).toHaveBeenCalledWith('Profil se ne može dohvatiti s poslužitelja.');
  });
});
