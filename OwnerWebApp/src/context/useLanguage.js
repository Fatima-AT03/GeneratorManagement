import { useContext } from "react";
import { LanguageContextInstance } from "./languageContextInstance";

export function useLanguage() {
  const ctx = useContext(LanguageContextInstance);

  if (!ctx) {
    throw new Error("useLanguage must be used within a LanguageProvider");
  }

  return ctx;
}
