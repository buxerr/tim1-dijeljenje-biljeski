import { beforeEach, describe, expect, it, vi } from 'vitest';
import { createProfileView } from '../../../profile-view.js';

const profile = {
  fullName: 'Niko Filipić',
  email: 'niko@student.hr',
  studyProgram: 'Programsko inženjerstvo',
};

describe('createProfileView', () => {
  let view;

  beforeEach(() => {
    document.body.innerHTML = `
      <h2 id="page-title"></h2>
      <p id="card-description"></p>
      <form id="profile-form">
        <input name="fullName" />
        <input name="email" />
        <input name="studyProgram" />
        <button type="submit"></button>
      </form>
      <p id="form-message"></p>
      <section id="profile-view" hidden>
        <span id="profile-avatar"></span>
        <h3 id="profile-view-title"></h3>
        <p id="profile-view-email"></p>
        <strong id="profile-view-program"></strong>
        <button id="edit-profile" type="button"></button>
      </section>`;
    view = createProfileView(document);
  });

  it('reads and trims all form fields', () => {
    document.querySelector('[name="fullName"]').value = '  Niko Filipić  ';
    document.querySelector('[name="email"]').value = ' niko@student.hr ';
    document.querySelector('[name="studyProgram"]').value = ' Programsko inženjerstvo ';

    expect(view.readForm()).toEqual(profile);
  });

  it('shows a blank form with the create-profile copy', () => {
    view.showMessage('Stara poruka');

    view.showForm();

    expect(document.querySelector('#profile-form').hidden).toBe(false);
    expect(document.querySelector('#profile-view').hidden).toBe(true);
    expect(document.querySelector('#page-title').textContent).toBe('Izradi svoj profil');
    expect(document.querySelector('#card-description').textContent)
      .toBe('Unesi osnovne podatke kako bi te kolege prepoznali.');
    expect(document.querySelector('#profile-form button[type="submit"]').textContent.trim())
      .toBe('Spremi profil →');
    expect(document.querySelector('#form-message').textContent).toBe('');
  });

  it('fills fields and shows edit-profile copy for an existing profile', () => {
    view.showForm(profile);

    expect(document.querySelector('[name="fullName"]').value).toBe(profile.fullName);
    expect(document.querySelector('[name="email"]').value).toBe(profile.email);
    expect(document.querySelector('[name="studyProgram"]').value).toBe(profile.studyProgram);
    expect(document.querySelector('#page-title').textContent).toBe('Uredi svoj profil');
    expect(document.querySelector('#card-description').textContent).toBe('Ažuriraj podatke na svom profilu.');
    expect(document.querySelector('#profile-form button[type="submit"]').textContent.trim())
      .toBe('Spremi promjene →');
  });

  it('shows profile values as text, hides the form and clears the message', () => {
    view.showMessage('Stara poruka');

    view.showProfile(profile);

    expect(document.querySelector('#profile-form').hidden).toBe(true);
    expect(document.querySelector('#profile-view').hidden).toBe(false);
    expect(document.querySelector('#profile-view-title').textContent).toBe(profile.fullName);
    expect(document.querySelector('#profile-view-email').textContent).toBe(profile.email);
    expect(document.querySelector('#profile-view-program').textContent).toBe(profile.studyProgram);
    expect(document.querySelector('#profile-avatar').textContent).toBe('N');
    expect(document.querySelector('#page-title').textContent).toBe('Tvoj profil');
    expect(document.querySelector('#card-description').textContent).toBe('Podaci spremljeni na poslužitelju.');
    expect(document.querySelector('#form-message').textContent).toBe('');
  });

  it('renders profile input as text instead of interpreting it as markup', () => {
    view.showProfile({ ...profile, fullName: '<img src=x onerror=alert(1)>' });

    expect(document.querySelector('#profile-view-title').textContent).toBe('<img src=x onerror=alert(1)>');
    expect(document.querySelector('#profile-view-title img')).toBeNull();
  });

  it('wires submit and edit callbacks to their respective controls', () => {
    const onSubmit = vi.fn();
    const onEdit = vi.fn();
    view.onSubmit(onSubmit);
    view.onEdit(onEdit);

    document.querySelector('#profile-form').dispatchEvent(new Event('submit', { bubbles: true }));
    document.querySelector('#edit-profile').click();

    expect(onSubmit).toHaveBeenCalledOnce();
    expect(onEdit).toHaveBeenCalledOnce();
  });

  it('shows a message as text', () => {
    view.showMessage('<img src=x>');

    expect(document.querySelector('#form-message').textContent).toBe('<img src=x>');
    expect(document.querySelector('#form-message img')).toBeNull();
  });
});
