export function createProfileView(documentRef = document) {
  const form = documentRef.querySelector('#profile-form');
  const view = documentRef.querySelector('#profile-view');
  const message = documentRef.querySelector('#form-message');
  const heading = documentRef.querySelector('#page-title');
  const description = documentRef.querySelector('#card-description');
  const editButton = documentRef.querySelector('#edit-profile');

  function showProfile(profile) {
    documentRef.querySelector('#profile-view-title').textContent = profile.fullName;
    documentRef.querySelector('#profile-view-email').textContent = profile.email;
    documentRef.querySelector('#profile-view-program').textContent = profile.studyProgram;
    documentRef.querySelector('#profile-avatar').textContent = profile.fullName.trim().charAt(0).toLocaleUpperCase('hr-HR');
    form.hidden = true;
    view.hidden = false;
    heading.textContent = 'Tvoj profil';
    description.textContent = 'Podaci koje si spremio u ovom pregledniku.';
    message.textContent = '';
  }

  function showForm(profile = null) {
    if (profile) {
      form.elements.fullName.value = profile.fullName;
      form.elements.email.value = profile.email;
      form.elements.studyProgram.value = profile.studyProgram;
    }

    view.hidden = true;
    form.hidden = false;
    heading.textContent = profile ? 'Uredi svoj profil' : 'Izradi svoj profil';
    description.textContent = profile
      ? 'Ažuriraj podatke na svom profilu.'
      : 'Unesi osnovne podatke kako bi te kolege prepoznali.';
    form.querySelector('button[type="submit"]').innerHTML = profile
      ? 'Spremi promjene <span aria-hidden="true">→</span>'
      : 'Spremi profil <span aria-hidden="true">→</span>';
    message.textContent = '';
  }

  function readForm() {
    return {
      fullName: form.elements.fullName.value.trim(),
      email: form.elements.email.value.trim(),
      studyProgram: form.elements.studyProgram.value.trim(),
    };
  }

  return {
    onSubmit(handler) {
      form.addEventListener('submit', handler);
    },
    onEdit(handler) {
      editButton.addEventListener('click', handler);
    },
    readForm,
    showForm,
    showMessage(text) {
      message.textContent = text;
    },
    showProfile,
  };
}
