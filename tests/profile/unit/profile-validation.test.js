import { describe, expect, it } from 'vitest';
import { createProfileValidator } from '../../../profile-validation.js';

describe('createProfileValidator', () => {
  const validator = createProfileValidator();

  it('reports missing fields and an invalid email', () => {
    const errors = validator.validate({ fullName: '', email: '', studyProgram: '' });

    expect(errors).toContain('Ispuni sva polja kako bi spremio profil.');
    expect(errors).toContain('Unesi ispravnu e-mail adresu.');
  });

  it('accepts a complete profile with a valid email', () => {
    expect(validator.validate({
      fullName: 'Niko Filipić',
      email: 'niko@student.hr',
      studyProgram: 'Programsko inženjerstvo',
    })).toEqual([]);
  });

  it('returns the messages from injected validation rules in order', () => {
    const custom = createProfileValidator([
      () => 'Prvo pravilo.',
      () => null,
      () => 'Drugo pravilo.',
    ]);

    expect(custom.validate({})).toEqual(['Prvo pravilo.', 'Drugo pravilo.']);
  });
});
