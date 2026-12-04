Feature: Language
  The language is chosen in the header, and the page is shown in it at once, without a reload.

  Scenario: Choosing a language shows the page in it without reloading
    Given I open the dashboard
    When I choose the language "Deutsch"
    Then I see the button "Menü"
    And the page was not reloaded
