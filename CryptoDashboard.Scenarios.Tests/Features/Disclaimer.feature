Feature: Disclaimer
  The site explains that its figures are not financial advice and under which licenses it is published.

  Scenario: The disclaimer says that the content is not financial advice
    Given I open the page "disclaimer"
    Then I see the page heading "Disclaimer"
    And I see the section "Not financial advice"

  Scenario: The disclaimer links the license and the third-party notices
    Given I open the page "disclaimer"
    Then I see the section "License and third-party components"
    And I see the link "MIT License (CryptoDashboard)"
    And I see the link "Third-party notices and licenses"
