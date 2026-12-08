const DEFAULT_RULES = [
  (profile) => {
    const requiredFields = ['fullName', 'email', 'studyProgram'];
    const hasMissingField = requiredFields.some((field) => !profile[field]);

    return hasMissingField
      ? 'Ispuni sva polja kako bi spremio profil.'
      : null;
  },
  (profile) => {
    const isValidEmail = /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(profile.email);

    return isValidEmail ? null : 'Unesi ispravnu e-mail adresu.';
  },
];

export function createProfileValidator(rules = DEFAULT_RULES) {
  return {
    validate(profile) {
      return rules.map((rule) => rule(profile)).filter(Boolean);
    },
  };
}
