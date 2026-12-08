// Svako pravilo prima naziv i vraća poruku greške ili null.
// Novo pravilo dodaje se u popis bez mijenjanja validatora.
const DEFAULT_RULES = [
  (name) => (name ? null : 'Unesi naziv predmeta.'),
];

export function createCourseValidator(rules = DEFAULT_RULES) {
  return {
    validate(name) {
      return rules.map((rule) => rule(name)).filter(Boolean);
    },
  };
}
