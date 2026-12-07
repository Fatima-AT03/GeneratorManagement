import { useEffect, useState } from "react";
import { translations, languageMeta } from "../i18n/translations";
import { LanguageContextInstance } from "./languageContextInstance";

export function LanguageProvider({ children }) {
  const [language, setLanguageState] = useState(
    () => localStorage.getItem("language") || "en",
  );

  useEffect(() => {
    document.documentElement.lang = language;
    document.documentElement.dir = languageMeta[language]?.dir || "ltr";
  }, [language]);

  const setLanguage = (lang) => {
    localStorage.setItem("language", lang);
    setLanguageState(lang);
  };

  const t = (key, vars) => {
    const value = key
      .split(".")
      .reduce((obj, part) => obj?.[part], translations[language]);

    if (typeof value !== "string") {
      return value ?? key;
    }

    if (!vars) {
      return value;
    }

    return Object.entries(vars).reduce(
      (str, [name, val]) => str.replaceAll(`{${name}}`, val),
      value,
    );
  };

  return (
    <LanguageContextInstance.Provider value={{ language, setLanguage, t }}>
      {children}
    </LanguageContextInstance.Provider>
  );
}
