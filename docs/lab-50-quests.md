# Lab 50 · Quest icon recovery

A quest task can display the icon of the exact item specified by its type. Restrict the lookup to supported item actions, one unambiguous catalog entry and one static icon. Ignore seasonal overrides and map art. For numbered mission icons, use the surviving image only if the quests are linked by a sequel or predecessor in the XML, the filename family matches at every step and there is only one surviving source. These are visual approximations marked same-item-thumbnail and same-event-thumbnail. Exact local originals take priority.

The optional local artwork adds six static images. They represent the city naming reward, hotel revenue and the four Edgar reward announcements. Keep the files and manifest outside Git. These changes leave objectives, rewards and saved progress alone.

Check the integration tests with linked, disconnected, ambiguous and seasonal fixtures. Compare each HTTP response to Lab 49, including existing approximations. Confirm the naming reward and both naming task images separately. A successful asset response does not establish that a quest is playable.
