Feature: Gemini Nano status
  The assistant runs Gemini Nano in the browser, and the status page explains how to get it running.

  Scenario: The status page explains how to get Gemini Nano running
    Given I open the page "gemini-nano"
    Then I see the page heading "Gemini Nano status"
    And I see the section "How to get Gemini Nano running"
