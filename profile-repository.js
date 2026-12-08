const STORAGE_KEY = 'biljeske.student-profile';

function hasRequiredFields(profile) {
  return Boolean(
    profile?.fullName
    && profile?.email
    && profile?.studyProgram,
  );
}

export function createProfileRepository(storage) {
  return {
    load() {
      try {
        const profile = JSON.parse(storage.getItem(STORAGE_KEY) || 'null');
        return hasRequiredFields(profile) ? profile : null;
      } catch {
        return null;
      }
    },

    save(profile) {
      storage.setItem(STORAGE_KEY, JSON.stringify(profile));
    },
  };
}
