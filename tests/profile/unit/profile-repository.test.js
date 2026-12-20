import { describe, expect, it, vi } from 'vitest';
import { createProfileRepository } from '../../../profile-repository.js';

const profile = {
  fullName: 'Niko Filipić',
  email: 'niko@student.hr',
  studyProgram: 'Programsko inženjerstvo',
};

function response({ status = 200, ok = true, body = profile } = {}) {
  return { status, ok, json: vi.fn().mockResolvedValue(body) };
}

describe('createProfileRepository', () => {
  it('returns null when the profile endpoint reports that no profile exists', async () => {
    const fetchImpl = vi.fn().mockResolvedValue(response({ status: 404, ok: false }));

    await expect(createProfileRepository(fetchImpl).load()).resolves.toBeNull();
    expect(fetchImpl).toHaveBeenCalledWith('/api/profile');
  });

  it('throws when loading fails for a reason other than a missing profile', async () => {
    const fetchImpl = vi.fn().mockResolvedValue(response({ status: 503, ok: false }));

    await expect(createProfileRepository(fetchImpl).load())
      .rejects.toThrow('Profil se nije mogao učitati.');
  });

  it('returns null when the server response does not contain required profile fields', async () => {
    const fetchImpl = vi.fn().mockResolvedValue(response({ body: { fullName: 'Niko' } }));

    await expect(createProfileRepository(fetchImpl).load()).resolves.toBeNull();
  });

  it('returns a complete profile from a successful response', async () => {
    const fetchImpl = vi.fn().mockResolvedValue(response());

    await expect(createProfileRepository(fetchImpl).load()).resolves.toEqual(profile);
    expect(fetchImpl).toHaveBeenCalledWith('/api/profile');
  });

  it('sends a JSON PUT and returns the saved profile', async () => {
    const fetchImpl = vi.fn().mockResolvedValue(response());

    await expect(createProfileRepository(fetchImpl).save(profile)).resolves.toEqual(profile);
    expect(fetchImpl).toHaveBeenCalledWith('/api/profile', {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(profile),
    });
  });

  it('throws when saving fails', async () => {
    const fetchImpl = vi.fn().mockResolvedValue(response({ status: 400, ok: false }));

    await expect(createProfileRepository(fetchImpl).save(profile))
      .rejects.toThrow('Profil se nije mogao spremiti.');
  });
});
