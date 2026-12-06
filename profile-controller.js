export function createProfileController({ view, repository, validator }) {
  function handleSubmit(event) {
    event.preventDefault();

    const profile = view.readForm();
    const errors = validator.validate(profile);

    if (errors.length > 0) {
      view.showMessage(errors[0]);
      return;
    }

    try {
      repository.save(profile);
      view.showProfile(profile);
    } catch {
      view.showMessage('Profil se nije mogao spremiti u ovom pregledniku.');
    }
  }

  view.onSubmit(handleSubmit);
  view.onEdit(() => view.showForm(repository.load()));

  return {
    initialize() {
      const profile = repository.load();

      if (profile) {
        view.showProfile(profile);
      } else {
        view.showForm();
      }
    },
  };
}
